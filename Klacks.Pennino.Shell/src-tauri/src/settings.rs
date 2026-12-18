// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! Shell settings in one JSON file in the app config dir: the server URL, the last circle position, the last place the
//! owner dragged the input bar to (kept apart, so folding the bar never moves the circle) and the last place and size of the
//! text window (a normal window of its own, independent of circle and bar).
//! An invalid stored server URL is never used; the default applies and the file text is kept for the owner to fix.

use crate::server_url::{default_server_url, parse_server_url, DEFAULT_SERVER_URL};
use serde::{Deserialize, Serialize};
use std::fs;
use std::io;
use std::path::PathBuf;
use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::{Arc, Mutex};
use std::thread;
use std::time::Duration;
use url::Url;

const SETTINGS_FILE_NAME: &str = "shell-settings.json";
const TEMP_FILE_SUFFIX: &str = "tmp";
const SAVE_DELAY: Duration = Duration::from_millis(500);

/// A window's top-left corner in physical pixels of the virtual desktop, and the scale factor of the monitor it was on
/// (missing in files written before 2026-12-17; then each monitor's own scale is assumed when it is restored).
#[derive(Serialize, Deserialize, Clone, Copy, PartialEq, Debug)]
pub struct SavedPosition {
    pub x: i32,
    pub y: i32,
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub scale: Option<f64>,
}

/// The text window's outer top-left corner in physical pixels of the virtual desktop, its inner size in logical pixels and
/// the scale factor of the monitor it was on.
#[derive(Serialize, Deserialize, Clone, Copy, PartialEq, Debug)]
pub struct SavedBounds {
    pub x: i32,
    pub y: i32,
    pub width: f64,
    pub height: f64,
    pub scale: f64,
}

#[derive(Serialize, Deserialize, Clone, Debug)]
#[serde(rename_all = "camelCase")]
pub struct ShellSettings {
    pub server_url: String,
    pub circle_position: Option<SavedPosition>,
    #[serde(default)]
    pub bar_position: Option<SavedPosition>,
    #[serde(default)]
    pub text_window_bounds: Option<SavedBounds>,
}

impl Default for ShellSettings {
    fn default() -> Self {
        Self { server_url: DEFAULT_SERVER_URL.to_string(), circle_position: None, bar_position: None, text_window_bounds: None }
    }
}

/// Holds the settings in memory and writes them to disk; position changes are written after a short quiet time.
pub struct SettingsStore {
    path: PathBuf,
    settings: Mutex<ShellSettings>,
    server_url: Url,
    save_generation: AtomicU64,
}

impl SettingsStore {
    /// Reads the settings file in the given config dir (or starts with defaults and writes them).
    pub fn load(config_dir: PathBuf) -> Self {
        let path = config_dir.join(SETTINGS_FILE_NAME);
        let existing = fs::read_to_string(&path)
            .ok()
            .and_then(|text| serde_json::from_str::<ShellSettings>(&text).ok());
        let file_missing = existing.is_none();
        let settings = existing.unwrap_or_default();
        let server_url = match parse_server_url(&settings.server_url) {
            Ok(url) => url,
            Err(error) => {
                eprintln!("server URL '{}' rejected ({error}), using {DEFAULT_SERVER_URL}", settings.server_url);
                default_server_url()
            }
        };
        let store = Self { path, settings: Mutex::new(settings), server_url, save_generation: AtomicU64::new(0) };
        if file_missing {
            store.save_now();
        }
        store
    }

    pub fn server_url(&self) -> Url {
        self.server_url.clone()
    }

    pub fn circle_position(&self) -> Option<SavedPosition> {
        self.lock().circle_position
    }

    pub fn bar_position(&self) -> Option<SavedPosition> {
        self.lock().bar_position
    }

    pub fn text_window_bounds(&self) -> Option<SavedBounds> {
        self.lock().text_window_bounds
    }

    /// Remembers the circle position and writes the file once the position stays unchanged for a moment.
    pub fn remember_circle_position(self: &Arc<Self>, position: SavedPosition) {
        let changed = {
            let mut settings = self.lock();
            let changed = settings.circle_position != Some(position);
            settings.circle_position = Some(position);
            changed
        };
        if changed {
            self.save_later();
        }
    }

    /// Remembers the place the owner dragged the bar to, written like the circle position.
    pub fn remember_bar_position(self: &Arc<Self>, position: SavedPosition) {
        let changed = {
            let mut settings = self.lock();
            let changed = settings.bar_position != Some(position);
            settings.bar_position = Some(position);
            changed
        };
        if changed {
            self.save_later();
        }
    }

    /// Remembers the text window's place and size (the owner moved or resized it), written like the circle position.
    pub fn remember_text_window_bounds(self: &Arc<Self>, bounds: SavedBounds) {
        let changed = {
            let mut settings = self.lock();
            let changed = settings.text_window_bounds != Some(bounds);
            settings.text_window_bounds = Some(bounds);
            changed
        };
        if changed {
            self.save_later();
        }
    }

    /// The window at the saved circle position now sits on a monitor with this scale (Windows reports a scale change after
    /// the move that crossed monitors); a position elsewhere is left alone.
    pub fn correct_circle_scale(self: &Arc<Self>, x: i32, y: i32, scale: f64) {
        let changed = {
            let mut settings = self.lock();
            correct_scale(&mut settings.circle_position, x, y, scale)
        };
        if changed {
            self.save_later();
        }
    }

    /// Like `correct_circle_scale`, for the bar.
    pub fn correct_bar_scale(self: &Arc<Self>, x: i32, y: i32, scale: f64) {
        let changed = {
            let mut settings = self.lock();
            correct_scale(&mut settings.bar_position, x, y, scale)
        };
        if changed {
            self.save_later();
        }
    }

    fn save_later(self: &Arc<Self>) {
        let generation = self.save_generation.fetch_add(1, Ordering::SeqCst) + 1;
        let store = Arc::clone(self);
        thread::spawn(move || {
            thread::sleep(SAVE_DELAY);
            if store.save_generation.load(Ordering::SeqCst) == generation {
                store.save_now();
            }
        });
    }

    fn save_now(&self) {
        if let Err(error) = self.write_file() {
            eprintln!("could not write {}: {error}", self.path.display());
        }
    }

    fn write_file(&self) -> io::Result<()> {
        let text = serde_json::to_string_pretty(&*self.lock()).map_err(io::Error::other)?;
        if let Some(dir) = self.path.parent() {
            fs::create_dir_all(dir)?;
        }
        let temp = self.path.with_extension(TEMP_FILE_SUFFIX);
        fs::write(&temp, text)?;
        fs::rename(&temp, &self.path)
    }

    fn lock(&self) -> std::sync::MutexGuard<'_, ShellSettings> {
        self.settings.lock().unwrap_or_else(|poisoned| poisoned.into_inner())
    }
}

fn correct_scale(saved: &mut Option<SavedPosition>, x: i32, y: i32, scale: f64) -> bool {
    match saved {
        Some(position) if position.x == x && position.y == y && position.scale != Some(scale) => {
            position.scale = Some(scale);
            true
        }
        _ => false,
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    fn temp_dir(name: &str) -> PathBuf {
        let dir = std::env::temp_dir().join(format!("pennino-shell-test-{name}-{}", std::process::id()));
        let _ = fs::remove_dir_all(&dir);
        dir
    }

    #[test]
    fn missing_file_gives_defaults_and_writes_them() {
        let dir = temp_dir("missing");
        let store = SettingsStore::load(dir.clone());
        assert_eq!(store.server_url().as_str(), DEFAULT_SERVER_URL);
        assert!(dir.join(SETTINGS_FILE_NAME).exists());
        let _ = fs::remove_dir_all(&dir);
    }

    #[test]
    fn invalid_server_url_falls_back_but_keeps_file_text() {
        let dir = temp_dir("invalid");
        fs::create_dir_all(&dir).unwrap();
        fs::write(dir.join(SETTINGS_FILE_NAME), r#"{"serverUrl":"http://192.168.1.5:5090","circlePosition":{"x":10,"y":20}}"#)
            .unwrap();
        let store = SettingsStore::load(dir.clone());
        assert_eq!(store.server_url().as_str(), DEFAULT_SERVER_URL);
        assert_eq!(store.circle_position(), Some(SavedPosition { x: 10, y: 20, scale: None }));
        assert_eq!(store.lock().server_url, "http://192.168.1.5:5090");
        assert_eq!(store.bar_position(), None);
        assert_eq!(store.text_window_bounds(), None);
        let _ = fs::remove_dir_all(&dir);
    }

    #[test]
    fn bar_position_is_written_apart_from_circle_position() {
        let dir = temp_dir("bar");
        let store = Arc::new(SettingsStore::load(dir.clone()));
        store.remember_circle_position(SavedPosition { x: 1, y: 2, scale: Some(2.0) });
        store.remember_bar_position(SavedPosition { x: -300, y: 400, scale: Some(1.0) });
        thread::sleep(SAVE_DELAY * 3);
        let reloaded = SettingsStore::load(dir.clone());
        assert_eq!(reloaded.circle_position(), Some(SavedPosition { x: 1, y: 2, scale: Some(2.0) }));
        assert_eq!(reloaded.bar_position(), Some(SavedPosition { x: -300, y: 400, scale: Some(1.0) }));
        let _ = fs::remove_dir_all(&dir);
    }

    #[test]
    fn text_window_bounds_are_written_and_read_back() {
        let dir = temp_dir("text");
        let store = Arc::new(SettingsStore::load(dir.clone()));
        let bounds = SavedBounds { x: -1490, y: 400, width: 520.5, height: 700.0, scale: 1.25 };
        store.remember_text_window_bounds(bounds);
        thread::sleep(SAVE_DELAY * 3);
        let reloaded = SettingsStore::load(dir.clone());
        assert_eq!(reloaded.text_window_bounds(), Some(bounds));
        let _ = fs::remove_dir_all(&dir);
    }

    #[test]
    fn scale_is_corrected_only_for_the_saved_place() {
        let mut saved = Some(SavedPosition { x: -2000, y: 600, scale: Some(2.0) });
        assert!(!correct_scale(&mut saved, -1999, 600, 1.0));
        assert!(correct_scale(&mut saved, -2000, 600, 1.0));
        assert_eq!(saved, Some(SavedPosition { x: -2000, y: 600, scale: Some(1.0) }));
        assert!(!correct_scale(&mut None, 0, 0, 1.0));
    }
}
