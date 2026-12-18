// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! Pure placement math in physical pixels of the virtual desktop (monitors left of or above the primary have negative
//! coordinates): keep a window inside a work area, dock the chat panel to the bar (above it in the lower half of the screen,
//! below it in the upper half), centre the bar on the circle, restore a saved position, restore or centre the text window
//! (a normal window with its own place and size) and pick a default circle position. `anchor` is the circle or the bar,
//! `area` the work area (screen without the taskbar) of the monitor that holds the anchor, never just the primary one.
//! Monitors can have different scale factors, so a window's physical size is computed for the monitor it goes to.

const HALF_DIVISOR: i32 = 2;

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub struct Rect {
    pub x: i32,
    pub y: i32,
    pub width: i32,
    pub height: i32,
}

impl Rect {
    fn right(&self) -> i32 {
        self.x + self.width
    }

    fn bottom(&self) -> i32 {
        self.y + self.height
    }

    fn centre_x(&self) -> i32 {
        self.x + self.width / HALF_DIVISOR
    }

    fn centre_y(&self) -> i32 {
        self.y + self.height / HALF_DIVISOR
    }
}

/// Where and how tall the chat panel opens next to the bar.
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub struct Placement {
    pub x: i32,
    pub y: i32,
    pub height: i32,
}

fn clamp_axis(value: i32, start: i32, length: i32, extent: i32) -> i32 {
    if length >= extent {
        start
    } else {
        value.clamp(start, start + extent - length)
    }
}

/// Moves a window of the given size so that it lies fully inside the area (top-left wins if it is too large).
pub fn clamp_into(x: i32, y: i32, width: i32, height: i32, area: Rect) -> (i32, i32) {
    (clamp_axis(x, area.x, width, area.width), clamp_axis(y, area.y, height, area.height))
}

/// The work area of one monitor and its scale factor (physical pixels per logical pixel).
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct ScaledArea {
    pub area: Rect,
    pub scale: f64,
}

/// A length in logical pixels as physical pixels on a monitor with the given scale.
pub fn physical(logical: f64, scale: f64) -> i32 {
    (logical * scale).round() as i32
}

/// A saved physical top-left position of a window whose size is given in logical pixels, restored into the work area of the
/// monitor the window overlaps most (Windows picks a window's monitor the same way), then clamped there with the size it
/// gets at that monitor's scale. `saved_scale` is the scale of the monitor the position was saved on; it fixes the window's
/// physical size for the overlap test (without it each monitor's own scale is tried). None when the window overlaps no
/// connected monitor any more (the monitor was unplugged), so the caller falls back to the primary monitor.
pub fn restore_saved(
    x: i32,
    y: i32,
    saved_scale: Option<f64>,
    logical_width: f64,
    logical_height: f64,
    areas: &[ScaledArea],
) -> Option<(i32, i32)> {
    best_area(x, y, saved_scale, logical_width, logical_height, areas).map(|scaled| {
        let width = physical(logical_width, scaled.scale);
        let height = physical(logical_height, scaled.scale);
        clamp_into(x, y, width, height, scaled.area)
    })
}

/// A window rectangle in physical pixels and the scale of the monitor it lies on.
#[derive(Clone, Copy, Debug, PartialEq)]
pub struct Fitted {
    pub rect: Rect,
    pub scale: f64,
}

/// A saved window (physical top-left, outer size in logical pixels, scale of the monitor it was saved on) restored onto the
/// monitor it overlaps most: its size taken at that monitor's scale and shrunk to the work area when larger, then moved fully
/// inside. None when it overlaps no connected monitor any more (the caller centres it instead).
pub fn restore_bounds(
    x: i32,
    y: i32,
    saved_scale: f64,
    logical_width: f64,
    logical_height: f64,
    areas: &[ScaledArea],
) -> Option<Fitted> {
    best_area(x, y, Some(saved_scale), logical_width, logical_height, areas)
        .map(|scaled| fit_at(x, y, logical_width, logical_height, *scaled))
}

/// A window of the given logical outer size centred in a work area, shrunk to it when larger.
pub fn centred_in(logical_width: f64, logical_height: f64, scaled: ScaledArea) -> Fitted {
    let (width, height) = shrunk(logical_width, logical_height, scaled);
    let area = scaled.area;
    fit_at(area.centre_x() - width / HALF_DIVISOR, area.centre_y() - height / HALF_DIVISOR, logical_width, logical_height, scaled)
}

fn fit_at(x: i32, y: i32, logical_width: f64, logical_height: f64, scaled: ScaledArea) -> Fitted {
    let (width, height) = shrunk(logical_width, logical_height, scaled);
    let (x, y) = clamp_into(x, y, width, height, scaled.area);
    Fitted { rect: Rect { x, y, width, height }, scale: scaled.scale }
}

fn shrunk(logical_width: f64, logical_height: f64, scaled: ScaledArea) -> (i32, i32) {
    (
        physical(logical_width, scaled.scale).min(scaled.area.width),
        physical(logical_height, scaled.scale).min(scaled.area.height),
    )
}

/// The connected monitor a window at this place overlaps most (Windows picks a window's monitor the same way); its physical
/// size is taken at `saved_scale`, else at each monitor's own scale.
fn best_area(
    x: i32,
    y: i32,
    saved_scale: Option<f64>,
    logical_width: f64,
    logical_height: f64,
    areas: &[ScaledArea],
) -> Option<&ScaledArea> {
    areas
        .iter()
        .map(|scaled| {
            let scale = saved_scale.unwrap_or(scaled.scale);
            let window = Rect { x, y, width: physical(logical_width, scale), height: physical(logical_height, scale) };
            (overlap(&window, &scaled.area), scaled)
        })
        .filter(|(shared, _)| *shared > 0)
        .max_by_key(|(shared, _)| *shared)
        .map(|(_, scaled)| scaled)
}

fn overlap(a: &Rect, b: &Rect) -> i64 {
    let width = (a.right().min(b.right()) - a.x.max(b.x)).max(0);
    let height = (a.bottom().min(b.bottom()) - a.y.max(b.y)).max(0);
    i64::from(width) * i64::from(height)
}

/// Position for a window centred on the anchor's centre (the bar at the circle's place), kept inside the area.
pub fn centred_on(anchor: Rect, width: i32, height: i32, area: Rect) -> (i32, i32) {
    clamp_into(anchor.centre_x() - width / HALF_DIVISOR, anchor.centre_y() - height / HALF_DIVISOR, width, height, area)
}

/// The chat panel docked to the anchor (the bar), with the bar's left edge and width: above the bar when the bar's centre lies
/// in the lower half of the area (or exactly in the middle), else below it. As tall as asked when that fits on that side, else
/// shortened to the room there (never below `min_height`); kept inside the area.
pub fn docked(anchor: Rect, height: i32, min_height: i32, area: Rect, gap: i32) -> Placement {
    let above = anchor.centre_y() >= area.centre_y();
    let room = if above { anchor.y - gap - area.y } else { area.bottom() - (anchor.bottom() + gap) };
    let height = height.min(room).max(min_height);
    let y = if above { anchor.y - gap - height } else { anchor.bottom() + gap };
    let (x, y) = clamp_into(anchor.x, y, anchor.width, height, area);
    Placement { x, y, height }
}

/// Default circle position: bottom right of the work area with a margin.
pub fn default_corner(size: i32, area: Rect, margin: i32) -> (i32, i32) {
    clamp_into(area.right() - size - margin, area.y + area.height - size - margin, size, size, area)
}

#[cfg(test)]
mod tests {
    use super::*;

    const AREA: Rect = Rect { x: 0, y: 0, width: 1920, height: 1040 };
    const GAP: i32 = 8;

    #[test]
    fn too_large_window_starts_at_area_origin() {
        let small = Rect { x: 100, y: 50, width: 300, height: 300 };
        assert_eq!(clamp_into(500, 500, 420, 640, small), (100, 50));
    }

    #[test]
    fn bar_is_centred_on_circle_and_kept_on_screen() {
        let circle = Rect { x: 900, y: 500, width: 64, height: 64 };
        assert_eq!(centred_on(circle, 640, 72, AREA), (612, 496));
        let corner = Rect { x: 1832, y: 952, width: 64, height: 64 };
        assert_eq!(centred_on(corner, 640, 72, AREA), (1280, 948));
    }

    /// The owner's layout on 2026-12-17: primary 2880x1920 at 200 % (work area without the taskbar 2880x1824), a 2560x1440
    /// monitor at 100 % to its left and a 3440x1440 monitor at 100 % left of that.
    const PRIMARY: ScaledArea = ScaledArea { area: Rect { x: 0, y: 0, width: 2880, height: 1824 }, scale: 2.0 };
    const LEFT: ScaledArea = ScaledArea { area: Rect { x: -2560, y: 0, width: 2560, height: 1440 }, scale: 1.0 };
    const FAR_LEFT: ScaledArea = ScaledArea { area: Rect { x: -6000, y: 0, width: 3440, height: 1440 }, scale: 1.0 };
    const LAYOUT: [ScaledArea; 3] = [PRIMARY, LEFT, FAR_LEFT];

    #[test]
    fn saved_position_is_kept_on_its_monitor_or_dropped() {
        assert_eq!(restore_saved(2000, 1700, Some(2.0), 640.0, 72.0, &LAYOUT), Some((1600, 1680)));
        assert_eq!(restore_saved(-900, 100, Some(1.0), 640.0, 72.0, &LAYOUT), Some((-900, 100)));
        assert_eq!(restore_saved(-5000, 1400, Some(1.0), 640.0, 72.0, &LAYOUT), Some((-5000, 1368)));
        assert_eq!(restore_saved(5000, 100, Some(1.0), 640.0, 72.0, &LAYOUT), None);
        assert_eq!(restore_saved(-100, 3000, None, 64.0, 64.0, &LAYOUT), None);
    }

    #[test]
    fn saved_position_takes_the_size_at_the_scale_of_its_monitor() {
        assert_eq!(restore_saved(2800, 1700, Some(2.0), 64.0, 64.0, &LAYOUT), Some((2752, 1696)));
        assert_eq!(restore_saved(-200, 1300, None, 64.0, 64.0, &LAYOUT), Some((-200, 1300)));
        assert_eq!(restore_saved(-100, 1300, Some(1.0), 64.0, 64.0, &LAYOUT), Some((-100, 1300)));
        assert_eq!(restore_saved(-60, 1300, Some(1.0), 640.0, 72.0, &LAYOUT), Some((0, 1300)));
    }

    #[test]
    fn lengths_follow_the_scale_of_the_target_monitor() {
        assert_eq!(physical(640.0, 2.0), 1280);
        assert_eq!(physical(420.0, 1.25), 525);
    }

    #[test]
    fn text_window_is_restored_with_its_size_on_its_monitor() {
        let restored = restore_bounds(-900, 100, 1.0, 500.0, 700.0, &LAYOUT);
        assert_eq!(restored, Some(Fitted { rect: Rect { x: -900, y: 100, width: 500, height: 700 }, scale: 1.0 }));
        let on_primary = restore_bounds(400, 200, 2.0, 500.0, 700.0, &LAYOUT);
        assert_eq!(on_primary, Some(Fitted { rect: Rect { x: 400, y: 200, width: 1000, height: 1400 }, scale: 2.0 }));
    }

    #[test]
    fn text_window_half_off_its_monitor_is_moved_fully_inside() {
        let restored = restore_bounds(-400, 1000, 1.0, 500.0, 700.0, &LAYOUT);
        assert_eq!(restored, Some(Fitted { rect: Rect { x: -500, y: 740, width: 500, height: 700 }, scale: 1.0 }));
    }

    #[test]
    fn text_window_larger_than_its_monitor_is_shrunk_to_the_work_area() {
        let restored = restore_bounds(-2000, 50, 1.0, 3000.0, 2000.0, &LAYOUT);
        assert_eq!(restored, Some(Fitted { rect: Rect { x: -2560, y: 0, width: 2560, height: 1440 }, scale: 1.0 }));
    }

    #[test]
    fn text_window_on_an_unplugged_monitor_is_not_restored() {
        assert_eq!(restore_bounds(5000, 100, 1.0, 500.0, 700.0, &LAYOUT), None);
        assert_eq!(restore_bounds(-100, 3000, 2.0, 500.0, 700.0, &LAYOUT), None);
    }

    #[test]
    fn text_window_opens_centred_on_the_monitor_at_its_scale() {
        assert_eq!(centred_in(420.0, 640.0, LEFT), Fitted { rect: Rect { x: -1490, y: 400, width: 420, height: 640 }, scale: 1.0 });
        assert_eq!(centred_in(420.0, 640.0, PRIMARY), Fitted { rect: Rect { x: 1020, y: 272, width: 840, height: 1280 }, scale: 2.0 });
        let flat = ScaledArea { area: Rect { x: 0, y: 0, width: 1920, height: 500 }, scale: 1.0 };
        assert_eq!(centred_in(420.0, 640.0, flat), Fitted { rect: Rect { x: 750, y: 0, width: 420, height: 500 }, scale: 1.0 });
    }

    #[test]
    fn bar_is_centred_on_a_circle_on_a_negative_monitor_and_kept_inside_it() {
        let circle = Rect { x: -64, y: 1376, width: 64, height: 64 };
        assert_eq!(centred_on(circle, 640, 72, LEFT.area), (-640, 1368));
        let circle_far = Rect { x: -6000, y: 0, width: 64, height: 64 };
        assert_eq!(centred_on(circle_far, 640, 72, FAR_LEFT.area), (-6000, 0));
    }

    #[test]
    fn default_corner_on_the_scaled_primary_excludes_the_taskbar() {
        assert_eq!(default_corner(physical(64.0, 2.0), PRIMARY.area, physical(24.0, 2.0)), (2704, 1648));
    }

    #[test]
    fn panel_docks_above_a_bar_in_the_lower_half_and_below_a_bar_in_the_upper_half() {
        let low = Rect { x: 1280, y: 948, width: 640, height: 72 };
        assert_eq!(docked(low, 480, 200, AREA, GAP), Placement { x: 1280, y: 460, height: 480 });
        let high = Rect { x: 600, y: 10, width: 640, height: 72 };
        assert_eq!(docked(high, 480, 200, AREA, GAP), Placement { x: 600, y: 90, height: 480 });
    }

    #[test]
    fn panel_docks_above_when_the_bar_sits_exactly_in_the_middle() {
        let middle = Rect { x: 600, y: 484, width: 640, height: 72 };
        assert_eq!(docked(middle, 480, 200, AREA, GAP), Placement { x: 600, y: 0, height: 476 });
    }

    #[test]
    fn panel_is_shortened_to_the_room_on_its_side_but_not_below_the_minimum() {
        let just_low = Rect { x: 600, y: 500, width: 640, height: 72 };
        assert_eq!(docked(just_low, 800, 200, AREA, GAP), Placement { x: 600, y: 0, height: 492 });
        let just_high = Rect { x: 600, y: 400, width: 640, height: 72 };
        assert_eq!(docked(just_high, 800, 200, AREA, GAP), Placement { x: 600, y: 480, height: 560 });
        let flat = Rect { x: 0, y: 0, width: 1920, height: 300 };
        let bar = Rect { x: 600, y: 200, width: 640, height: 72 };
        assert_eq!(docked(bar, 480, 240, flat, GAP), Placement { x: 600, y: 0, height: 240 });
    }

    #[test]
    fn panel_keeps_the_bar_width_and_stays_inside_the_area() {
        let over_the_edge = Rect { x: 1400, y: 948, width: 640, height: 72 };
        assert_eq!(docked(over_the_edge, 480, 200, AREA, 0), Placement { x: 1280, y: 468, height: 480 });
    }

    #[test]
    fn panel_stays_on_the_monitor_of_the_bar_with_negative_coordinates() {
        let low = Rect { x: -700, y: 1300, width: 640, height: 72 };
        assert_eq!(docked(low, 480, 200, LEFT.area, GAP), Placement { x: -700, y: 812, height: 480 });
        let top_left = Rect { x: -2560, y: 10, width: 640, height: 72 };
        assert_eq!(docked(top_left, 480, 200, LEFT.area, GAP), Placement { x: -2560, y: 90, height: 480 });
    }

    #[test]
    fn panel_on_the_scaled_primary_uses_physical_sizes() {
        let scale = PRIMARY.scale;
        let bar = Rect { x: 1600, y: 1680, width: physical(640.0, scale), height: physical(72.0, scale) };
        let placement = docked(bar, physical(480.0, scale), physical(200.0, scale), PRIMARY.area, physical(8.0, scale));
        assert_eq!(placement, Placement { x: 1600, y: 704, height: 960 });
    }

    #[test]
    fn default_corner_is_bottom_right() {
        assert_eq!(default_corner(64, AREA, 24), (1832, 952));
    }
}
