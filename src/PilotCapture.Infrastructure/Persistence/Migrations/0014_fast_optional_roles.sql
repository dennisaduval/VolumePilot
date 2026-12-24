ALTER TABLE fast_capture_images ADD COLUMN is_secondary INTEGER NOT NULL DEFAULT 0 CHECK (is_secondary IN (0, 1));
ALTER TABLE fast_capture_images ADD COLUMN is_banner INTEGER NOT NULL DEFAULT 0 CHECK (is_banner IN (0, 1));
CREATE UNIQUE INDEX ix_fast_secondary_slot ON fast_capture_images(team_id, player_number) WHERE is_secondary = 1;
CREATE UNIQUE INDEX ix_fast_banner_slot ON fast_capture_images(team_id, player_number) WHERE is_banner = 1;
