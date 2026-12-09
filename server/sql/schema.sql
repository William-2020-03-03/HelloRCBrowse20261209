-- Idempotent initialization for this dedicated learning schema; existing rows are not reset.
CREATE SCHEMA IF NOT EXISTS hello_rcbrowse;

CREATE TABLE IF NOT EXISTS hello_rcbrowse.obligation (
    id bigint PRIMARY KEY,
    title text NOT NULL,
    compliance_status integer NOT NULL DEFAULT 1 CHECK (compliance_status BETWEEN 1 AND 3),
    version bigint NOT NULL DEFAULT 1 CHECK (version > 0),
    updated_at timestamptz NOT NULL DEFAULT now(),
    updated_by text NOT NULL DEFAULT 'seed'
);

CREATE TABLE IF NOT EXISTS hello_rcbrowse.obligation_history (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    obligation_id bigint NOT NULL REFERENCES hello_rcbrowse.obligation(id),
    new_status integer NOT NULL CHECK (new_status BETWEEN 1 AND 3),
    new_version bigint NOT NULL,
    changed_at timestamptz NOT NULL,
    changed_by text NOT NULL,
    UNIQUE (obligation_id, new_version)
);

INSERT INTO hello_rcbrowse.obligation (id, title)
VALUES (1, 'Hello Obligation 1'), (2, 'Hello Obligation 2'), (3, 'Hello Obligation 3')
ON CONFLICT (id) DO NOTHING;
