CREATE TABLE IF NOT EXISTS processed_events (
    event_id TEXT NOT NULL,
    handled_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    consumer_service TEXT NOT NULL,
    PRIMARY KEY (event_id, consumer_service)
);

CREATE INDEX IF NOT EXISTS idx_processed_events_consumer 
    ON processed_events(consumer_service, handled_at);

CREATE INDEX IF NOT EXISTS idx_processed_events_handled_at 
    ON processed_events(handled_at);

