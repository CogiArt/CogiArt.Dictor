// Copyright (c) Heribert Gasparoli. SPDX-License-Identifier: AGPL-3.0-only

//! Pure placement math in physical pixels: keep a window inside a work area, put the text window beside the circle,
//! and pick a default circle position. `anchor` is the circle, `area` the monitor work area.

const HALF_DIVISOR: i32 = 2;

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub struct Rect {
    pub x: i32,
    pub y: i32,
    pub width: i32,
    pub height: i32,
}

impl Rect {
    /// True when the centre of a window at (x, y) with the given size lies inside this rect.
    pub fn contains_centre_of(&self, x: i32, y: i32, width: i32, height: i32) -> bool {
        self.contains(x + width / HALF_DIVISOR, y + height / HALF_DIVISOR)
    }

    pub fn contains(&self, x: i32, y: i32) -> bool {
        x >= self.x && y >= self.y && x < self.x + self.width && y < self.y + self.height
    }

    fn right(&self) -> i32 {
        self.x + self.width
    }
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

/// Position for a window beside the anchor: left of it when there is room, else right, top aligned, kept inside.
pub fn beside(anchor: Rect, width: i32, height: i32, area: Rect, gap: i32) -> (i32, i32) {
    let left_x = anchor.x - gap - width;
    let right_x = anchor.right() + gap;
    let x = if left_x >= area.x {
        left_x
    } else if right_x + width <= area.right() {
        right_x
    } else {
        left_x
    };
    clamp_into(x, anchor.y, width, height, area)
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
    fn opens_left_of_circle_when_room() {
        let circle = Rect { x: 1800, y: 900, width: 64, height: 64 };
        assert_eq!(beside(circle, 420, 640, AREA, GAP), (1372, 400));
    }

    #[test]
    fn opens_right_of_circle_at_left_edge() {
        let circle = Rect { x: 10, y: 100, width: 64, height: 64 };
        assert_eq!(beside(circle, 420, 640, AREA, GAP), (82, 100));
    }

    #[test]
    fn too_large_window_starts_at_area_origin() {
        let small = Rect { x: 100, y: 50, width: 300, height: 300 };
        assert_eq!(clamp_into(500, 500, 420, 640, small), (100, 50));
    }

    #[test]
    fn second_monitor_with_negative_coordinates() {
        let area = Rect { x: -1280, y: 0, width: 1280, height: 984 };
        let circle = Rect { x: -100, y: 10, width: 64, height: 64 };
        assert_eq!(beside(circle, 420, 640, area, GAP), (-528, 10));
    }

    #[test]
    fn default_corner_is_bottom_right() {
        assert_eq!(default_corner(64, AREA, 24), (1832, 952));
        assert!(AREA.contains(1832, 952));
        assert!(!AREA.contains(1920, 0));
        assert!(AREA.contains_centre_of(1880, 10, 64, 64));
        assert!(!AREA.contains_centre_of(1890, 10, 64, 64));
    }
}
