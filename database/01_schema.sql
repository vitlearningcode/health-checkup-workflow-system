-- =====================================================================
-- HEALTH CHECKUP SYSTEM — POSTGRESQL DDL v3.5 FINAL (CONSOLIDATED)
-- Chuẩn pháp lý: TT 32/2023/TT-BYT sửa đổi bởi TT 25/2026/TT-BYT (PL XXIV)
-- Kiến trúc    : Pragmatic Modular Monolith (6 Schemas, 22 Tables)
--   • Shared Kernel : iam
--   • Core Module   : ksk + catalog
--   • Satellites    : billing (Cách A), diagnostics (0 Cross-Schema FK)
--   • Compliance    : audit (Append-only bằng DB Role + Trigger)
-- =====================================================================
CREATE SCHEMA IF NOT EXISTS iam;
CREATE SCHEMA IF NOT EXISTS catalog;
CREATE SCHEMA IF NOT EXISTS ksk;
CREATE SCHEMA IF NOT EXISTS billing;
CREATE SCHEMA IF NOT EXISTS diagnostics;
CREATE SCHEMA IF NOT EXISTS audit;

CREATE EXTENSION IF NOT EXISTS pgcrypto;

-- =====================================================================
-- 1. SCHEMA: IAM (Shared Kernel)
-- =====================================================================
CREATE TABLE iam.user_accounts (
    id            UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    username      VARCHAR(64)   NOT NULL UNIQUE,
    password_hash VARCHAR(255)  NOT NULL,
    full_name     VARCHAR(150)  NOT NULL,
    email         VARCHAR(150)  UNIQUE,
    roles         VARCHAR(40)[] NOT NULL,
    is_active     BOOLEAN       NOT NULL DEFAULT TRUE,
    created_at    TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    CONSTRAINT ck_users_roles_valid CHECK (
        cardinality(roles) >= 1
        AND array_position(roles, NULL) IS NULL
        AND roles <@ ARRAY[
            'ADMIN', 'RECEPTIONIST', 'CASHIER', 'NURSE',
            'SPECIALTY_DOCTOR', 'LAB_TECH', 'DIAGNOSTIC_DOCTOR',
            'CONCLUDING_DOCTOR', 'CLINICAL_DIRECTOR'
        ]::VARCHAR(40)[]
    )
);

CREATE TABLE iam.practitioners (
    id                  UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_account_id     UUID         UNIQUE REFERENCES iam.user_accounts(id) ON DELETE RESTRICT,
    practitioner_code   VARCHAR(32)  NOT NULL UNIQUE,
    full_name           VARCHAR(150) NOT NULL,
    professional_title  VARCHAR(80)  NOT NULL,
    license_number      VARCHAR(64)  NOT NULL UNIQUE,
    license_issued_date DATE         NOT NULL,
    license_expiry_date DATE,
    can_conclude_ksk    BOOLEAN      NOT NULL DEFAULT FALSE,
    signature_image_url TEXT,
    is_active           BOOLEAN      NOT NULL DEFAULT TRUE,
    CONSTRAINT ck_practitioners_license_dates CHECK (
        license_expiry_date IS NULL OR license_expiry_date > license_issued_date
    )
);

CREATE TABLE iam.specialties (
    id                  UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    parent_specialty_id UUID          REFERENCES iam.specialties(id) ON DELETE RESTRICT,
    code                VARCHAR(32)   NOT NULL UNIQUE,
    name                VARCHAR(120)  NOT NULL,
    is_leaf             BOOLEAN       NOT NULL DEFAULT TRUE,
    default_price       NUMERIC(14,2) NOT NULL DEFAULT 0 CHECK (default_price >= 0),
    display_order       SMALLINT      NOT NULL CHECK (display_order > 0),
    is_active           BOOLEAN       NOT NULL DEFAULT TRUE,
    CONSTRAINT ck_spec_no_self_parent CHECK (parent_specialty_id IS NULL OR parent_specialty_id <> id),
    CONSTRAINT ck_spec_two_level CHECK (parent_specialty_id IS NULL OR is_leaf = TRUE)
);

CREATE TABLE iam.practitioner_specialties (
    id                     UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    practitioner_id        UUID        NOT NULL REFERENCES iam.practitioners(id) ON DELETE RESTRICT,
    specialty_id           UUID        NOT NULL REFERENCES iam.specialties(id) ON DELETE RESTRICT,
    assignment_decision_no VARCHAR(80) NOT NULL,
    effective_from         DATE        NOT NULL,
    effective_to           DATE,
    is_active              BOOLEAN     NOT NULL DEFAULT TRUE,
    CONSTRAINT uq_practitioner_specialty_period UNIQUE (practitioner_id, specialty_id, effective_from),
    CONSTRAINT ck_ps_dates CHECK (effective_to IS NULL OR effective_to >= effective_from)
);

-- =====================================================================
-- 2. SCHEMA: CATALOG (Core Module — Metadata & Versioning)
-- =====================================================================
CREATE TABLE catalog.exam_template_versions (
    id              UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    form_code       VARCHAR(50)  NOT NULL,
    version_no      SMALLINT     NOT NULL CHECK (version_no > 0),
    title           VARCHAR(200) NOT NULL,
    legal_basis     VARCHAR(150) NOT NULL,
    min_age_years   SMALLINT     NOT NULL DEFAULT 0 CHECK (min_age_years >= 0),
    max_age_years   SMALLINT,
    conclusion_mode VARCHAR(30)  NOT NULL,
    effective_from  DATE         NOT NULL,
    effective_to    DATE,
    status          VARCHAR(20)  NOT NULL DEFAULT 'DRAFT',
    CONSTRAINT uq_template_form_ver UNIQUE (form_code, version_no),
    CONSTRAINT ck_tpl_age CHECK (max_age_years IS NULL OR max_age_years >= min_age_years),
    CONSTRAINT ck_tpl_dates CHECK (effective_to IS NULL OR effective_to >= effective_from),
    CONSTRAINT ck_tpl_mode CHECK (conclusion_mode IN (
        'CLASSIFICATION_1_5', 'DRIVER_FITNESS', 'SPECIALTY_ONLY',
        'PEDIATRIC_UNDER_6', 'PSYCHIATRIC_ICD10'
    )),
    CONSTRAINT ck_tpl_status CHECK (status IN ('DRAFT', 'ACTIVE', 'RETIRED'))
);

CREATE UNIQUE INDEX uq_template_single_active
    ON catalog.exam_template_versions (form_code)
    WHERE status = 'ACTIVE';

CREATE TABLE catalog.clinical_parameter_defs (
    id                  UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    template_version_id UUID          NOT NULL REFERENCES catalog.exam_template_versions(id) ON DELETE RESTRICT,
    specialty_id        UUID          NOT NULL REFERENCES iam.specialties(id) ON DELETE RESTRICT,
    param_code          VARCHAR(64)   NOT NULL,
    param_name          VARCHAR(150)  NOT NULL,
    sub_group           VARCHAR(100),
    data_type           VARCHAR(20)   NOT NULL,
    unit                VARCHAR(30),
    enum_options_json   JSONB,
    valid_min           NUMERIC(12,4),
    valid_max           NUMERIC(12,4),
    normal_min_male     NUMERIC(12,4),
    normal_max_male     NUMERIC(12,4),
    normal_min_female   NUMERIC(12,4),
    normal_max_female   NUMERIC(12,4),
    is_required         BOOLEAN       NOT NULL DEFAULT TRUE,
    applicable_gender   VARCHAR(10)   NOT NULL DEFAULT 'ALL',
    display_order       SMALLINT      NOT NULL CHECK (display_order > 0),
    CONSTRAINT uq_param_def UNIQUE (template_version_id, param_code),
    CONSTRAINT ck_param_type CHECK (data_type IN ('NUMERIC', 'TEXT', 'BOOLEAN', 'ENUM')),
    CONSTRAINT ck_param_gender CHECK (applicable_gender IN ('ALL', 'MALE', 'FEMALE')),
    CONSTRAINT ck_param_enum_opts CHECK (
        data_type <> 'ENUM'
        OR (enum_options_json IS NOT NULL AND jsonb_typeof(enum_options_json) = 'array' AND jsonb_array_length(enum_options_json) > 0)
    ),
    CONSTRAINT ck_param_valid_range CHECK (valid_min IS NULL OR valid_max IS NULL OR valid_max >= valid_min),
    CONSTRAINT ck_param_norm_male CHECK (normal_min_male IS NULL OR normal_max_male IS NULL OR normal_max_male >= normal_min_male),
    CONSTRAINT ck_param_norm_female CHECK (normal_min_female IS NULL OR normal_max_female IS NULL OR normal_max_female >= normal_min_female)
);

CREATE TABLE catalog.service_packages (
    id                  UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    package_code        VARCHAR(40)   NOT NULL UNIQUE,
    package_name        VARCHAR(200)  NOT NULL,
    template_version_id UUID          NOT NULL REFERENCES catalog.exam_template_versions(id) ON DELETE RESTRICT,
    purpose_type        VARCHAR(30)   NOT NULL,
    applicable_gender   VARCHAR(10)   NOT NULL DEFAULT 'ALL',
    base_price          NUMERIC(14,2) NOT NULL CHECK (base_price >= 0),
    is_active           BOOLEAN       NOT NULL DEFAULT TRUE,
    CONSTRAINT ck_pkg_purpose CHECK (purpose_type IN (
        'STUDY_OR_WORK', 'PERIODIC', 'ON_DEMAND', 'DRIVER_LICENSE', 'PSYCHIATRIC'
    )),
    CONSTRAINT ck_pkg_gender CHECK (applicable_gender IN ('ALL', 'MALE', 'FEMALE'))
);

CREATE TABLE catalog.service_package_items (
    id                    UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    service_package_id    UUID          NOT NULL REFERENCES catalog.service_packages(id) ON DELETE CASCADE,
    item_type             VARCHAR(20)   NOT NULL,
    specialty_id          UUID          REFERENCES iam.specialties(id) ON DELETE RESTRICT,
    diagnostic_service_id UUID, -- Logical ref -> diagnostics.diagnostic_services(id)
    is_required           BOOLEAN       NOT NULL DEFAULT TRUE,
    allow_exemption       BOOLEAN       NOT NULL DEFAULT FALSE,
    applicable_gender     VARCHAR(10)   NOT NULL DEFAULT 'ALL',
    item_price_snapshot   NUMERIC(14,2) NOT NULL DEFAULT 0 CHECK (item_price_snapshot >= 0),
    CONSTRAINT ck_pkg_item_type CHECK (item_type IN ('CLINICAL_SPECIALTY', 'DIAGNOSTIC_SERVICE')),
    CONSTRAINT ck_pkg_item_gender CHECK (applicable_gender IN ('ALL', 'MALE', 'FEMALE')),
    CONSTRAINT ck_pkg_item_xor CHECK (
        (item_type = 'CLINICAL_SPECIALTY' AND specialty_id IS NOT NULL AND diagnostic_service_id IS NULL)
        OR
        (item_type = 'DIAGNOSTIC_SERVICE' AND diagnostic_service_id IS NOT NULL AND specialty_id IS NULL)
    )
);

CREATE UNIQUE INDEX uq_pkg_item_specialty
    ON catalog.service_package_items (service_package_id, specialty_id)
    WHERE specialty_id IS NOT NULL;

CREATE UNIQUE INDEX uq_pkg_item_diag
    ON catalog.service_package_items (service_package_id, diagnostic_service_id)
    WHERE diagnostic_service_id IS NOT NULL;

-- =====================================================================
-- 3. SCHEMA: KSK (Core Module — Health Checkup Engine)
-- =====================================================================
CREATE TABLE ksk.patients (
    id                      UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    citizen_id_type         VARCHAR(20)  NOT NULL DEFAULT 'CCCD',
    nationality_code        CHAR(2)      NOT NULL DEFAULT 'VN',
    citizen_id              VARCHAR(20)  NOT NULL,
    citizen_id_issued_date  DATE,
    citizen_id_issued_place VARCHAR(150),
    full_name               VARCHAR(150) NOT NULL,
    date_of_birth           DATE         NOT NULL CHECK (date_of_birth >= DATE '1900-01-01'),
    gender                  VARCHAR(10)  NOT NULL,
    ethnicity               VARCHAR(50),
    blood_type              VARCHAR(10),
    phone_number            VARCHAR(20),
    current_province        VARCHAR(100),
    current_ward            VARCHAR(100),
    current_street_address  VARCHAR(255),
    occupation              VARCHAR(120),
    workplace_name          VARCHAR(200),
    latest_portrait_url     TEXT,
    created_at              TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at              TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    CONSTRAINT uq_patient_identity UNIQUE (citizen_id_type, nationality_code, citizen_id),
    CONSTRAINT ck_patient_id_type CHECK (citizen_id_type IN ('CCCD', 'PERSONAL_ID', 'PASSPORT')),
    CONSTRAINT ck_patient_nationality CHECK (nationality_code ~ '^[A-Z]{2}$'),
    CONSTRAINT ck_patient_vn_12digits CHECK (
        citizen_id_type NOT IN ('CCCD', 'PERSONAL_ID')
        OR (nationality_code = 'VN' AND citizen_id ~ '^[0-9]{12}$')
    ),
    CONSTRAINT ck_patient_issued_date CHECK (
        citizen_id_issued_date IS NULL OR citizen_id_issued_date >= date_of_birth
    ),
    CONSTRAINT ck_patient_gender CHECK (gender IN ('MALE', 'FEMALE')),
    CONSTRAINT ck_patient_blood_type CHECK (
        blood_type IS NULL OR blood_type IN ('A+', 'A-', 'B+', 'B-', 'AB+', 'AB-', 'O+', 'O-', 'A', 'B', 'AB', 'O')
    )
);

CREATE TABLE ksk.corporate_contracts (
    id                        UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    contract_code             VARCHAR(40)  NOT NULL UNIQUE,
    company_name              VARCHAR(250) NOT NULL,
    tax_code                  VARCHAR(20)  NOT NULL,
    contact_person            VARCHAR(150) NOT NULL,
    contact_phone             VARCHAR(20)  NOT NULL,
    default_package_male_id   UUID         NOT NULL REFERENCES catalog.service_packages(id) ON DELETE RESTRICT,
    default_package_female_id UUID         NOT NULL REFERENCES catalog.service_packages(id) ON DELETE RESTRICT,
    expected_headcount        INT          NOT NULL CHECK (expected_headcount > 0),
    start_date                DATE         NOT NULL,
    end_date                  DATE         NOT NULL,
    status                    VARCHAR(20)  NOT NULL DEFAULT 'DRAFT',
    row_version               INT          NOT NULL DEFAULT 1,
    created_at                TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    CONSTRAINT ck_contract_dates CHECK (end_date >= start_date),
    CONSTRAINT ck_contract_status CHECK (status IN ('DRAFT', 'ACTIVE', 'COMPLETED', 'CANCELLED'))
);

CREATE TABLE ksk.exam_cases (
    id                       UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    case_code                VARCHAR(40)   NOT NULL UNIQUE,
    patient_id               UUID          NOT NULL REFERENCES ksk.patients(id) ON DELETE RESTRICT,
    patient_snapshot_json    JSONB         NOT NULL,
    guardian_snapshot_json   JSONB,
    portrait_image_url       TEXT,
    template_version_id      UUID          NOT NULL REFERENCES catalog.exam_template_versions(id) ON DELETE RESTRICT,
    service_package_id       UUID          REFERENCES catalog.service_packages(id) ON DELETE RESTRICT,
    corporate_contract_id    UUID          REFERENCES ksk.corporate_contracts(id) ON DELETE RESTRICT,
    exam_mode                VARCHAR(20)   NOT NULL,
    purpose_type             VARCHAR(30)   NOT NULL,
    requires_vitals          BOOLEAN       NOT NULL DEFAULT TRUE,
    subject_category         VARCHAR(80),
    payment_source           VARCHAR(80),
    exam_reason              VARCHAR(255),
    medical_history_json     JSONB         NOT NULL DEFAULT '{}'::jsonb,
    history_declared_at      TIMESTAMPTZ,
    consent_accepted         BOOLEAN       NOT NULL DEFAULT TRUE,
    package_price_snapshot   NUMERIC(14,2) NOT NULL DEFAULT 0 CHECK (package_price_snapshot >= 0),
    billing_status           VARCHAR(20)   NOT NULL,
    status                   VARCHAR(30)   NOT NULL,
    cancel_reason            TEXT,
    pending_amendment_reason TEXT,
    amendment_opened_by      UUID          REFERENCES iam.user_accounts(id) ON DELETE RESTRICT,
    amendment_opened_at      TIMESTAMPTZ,
    amendment_has_changes    BOOLEAN       NOT NULL DEFAULT FALSE,
    registered_by            UUID          NOT NULL REFERENCES iam.user_accounts(id) ON DELETE RESTRICT,
    registered_at            TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    concluded_at             TIMESTAMPTZ,
    valid_until_date         DATE,
    row_version              INT           NOT NULL DEFAULT 1,
    CONSTRAINT ck_case_mode CHECK (exam_mode IN ('INDIVIDUAL', 'CORPORATE_BATCH')),
    CONSTRAINT ck_case_purpose CHECK (purpose_type IN (
        'STUDY_OR_WORK', 'PERIODIC', 'ON_DEMAND', 'DRIVER_LICENSE', 'PSYCHIATRIC'
    )),
    CONSTRAINT ck_case_package_required CHECK (
        purpose_type = 'ON_DEMAND' OR service_package_id IS NOT NULL
    ),
    CONSTRAINT ck_case_psychiatric_rule CHECK (
        purpose_type <> 'PSYCHIATRIC' OR exam_mode = 'INDIVIDUAL'
    ),
    CONSTRAINT ck_case_billing CHECK (billing_status IN ('UNPAID', 'PAID', 'CONTRACT_DEBT')),
    CONSTRAINT ck_case_billing_mode CHECK (
        exam_mode <> 'INDIVIDUAL' OR billing_status <> 'CONTRACT_DEBT'
    ),
    CONSTRAINT ck_case_billing_gate CHECK (
        status NOT IN ('IN_PROGRESS', 'READY_FOR_CONCLUSION', 'CONCLUDED_LOCKED', 'AMENDED')
        OR billing_status IN ('PAID', 'CONTRACT_DEBT')
    ),
    CONSTRAINT ck_case_status CHECK (status IN (
        'REGISTERED', 'IN_PROGRESS', 'READY_FOR_CONCLUSION',
        'CONCLUDED_LOCKED', 'AMENDED', 'CANCELLED'
    )),
    CONSTRAINT ck_case_contract_binding CHECK (
        (exam_mode = 'CORPORATE_BATCH' AND corporate_contract_id IS NOT NULL)
        OR
        (exam_mode = 'INDIVIDUAL' AND corporate_contract_id IS NULL)
    ),
    CONSTRAINT ck_case_cancel_reason CHECK (
        status <> 'CANCELLED' OR (cancel_reason IS NOT NULL AND length(trim(cancel_reason)) >= 5)
    ),
    CONSTRAINT ck_case_concluded_at CHECK (
        (status IN ('CONCLUDED_LOCKED', 'AMENDED') AND concluded_at IS NOT NULL)
        OR
        (status NOT IN ('CONCLUDED_LOCKED', 'AMENDED') AND concluded_at IS NULL)
    ),
    CONSTRAINT ck_case_valid_until CHECK (
        valid_until_date IS NULL OR concluded_at IS NOT NULL
    ),
    CONSTRAINT ck_case_amendment_state CHECK (
        (
            status = 'AMENDED'
            AND concluded_at IS NOT NULL
            AND amendment_opened_at IS NOT NULL
            AND amendment_opened_by IS NOT NULL
            AND pending_amendment_reason IS NOT NULL
            AND length(trim(pending_amendment_reason)) >= 10
        )
        OR
        (
            status <> 'AMENDED'
            AND pending_amendment_reason IS NULL
            AND amendment_opened_by IS NULL
            AND amendment_opened_at IS NULL
        )
    ),
    CONSTRAINT ck_case_amendment_dirty CHECK (
        status = 'AMENDED' OR amendment_has_changes = FALSE
    )
);

CREATE UNIQUE INDEX uq_exam_cases_open_per_patient_purpose
    ON ksk.exam_cases (patient_id, purpose_type)
    WHERE status IN ('REGISTERED', 'IN_PROGRESS', 'READY_FOR_CONCLUSION');

CREATE UNIQUE INDEX uq_exam_cases_patient_per_contract
    ON ksk.exam_cases (corporate_contract_id, patient_id)
    WHERE corporate_contract_id IS NOT NULL AND status <> 'CANCELLED';

CREATE INDEX ix_exam_cases_status_date ON ksk.exam_cases (status, registered_at DESC);
CREATE INDEX ix_exam_cases_contract ON ksk.exam_cases (corporate_contract_id)
    WHERE corporate_contract_id IS NOT NULL;

CREATE TABLE ksk.batch_import_jobs (
    id                    UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    corporate_contract_id UUID         NOT NULL REFERENCES ksk.corporate_contracts(id) ON DELETE RESTRICT,
    file_name             VARCHAR(255) NOT NULL,
    file_hash_sha256      VARCHAR(64)  NOT NULL,
    total_rows            INT          NOT NULL DEFAULT 0 CHECK (total_rows >= 0),
    valid_rows            INT          NOT NULL DEFAULT 0 CHECK (valid_rows >= 0),
    invalid_rows          INT          NOT NULL DEFAULT 0 CHECK (invalid_rows >= 0),
    skipped_rows          INT          NOT NULL DEFAULT 0 CHECK (skipped_rows >= 0),
    imported_rows         INT          NOT NULL DEFAULT 0 CHECK (imported_rows >= 0),
    status                VARCHAR(20)  NOT NULL,
    uploaded_by           UUID         NOT NULL REFERENCES iam.user_accounts(id) ON DELETE RESTRICT,
    created_at            TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    CONSTRAINT ck_batch_status CHECK (status IN (
        'UPLOADED', 'VALIDATED', 'PARTIALLY_IMPORTED', 'COMPLETED', 'FAILED', 'CANCELLED'
    )),
    CONSTRAINT ck_batch_counts CHECK (
        valid_rows + invalid_rows + skipped_rows <= total_rows
        AND imported_rows <= valid_rows
    )
);

CREATE UNIQUE INDEX uq_batch_file_idempotency
    ON ksk.batch_import_jobs (corporate_contract_id, file_hash_sha256)
    WHERE status NOT IN ('FAILED', 'CANCELLED');

CREATE TABLE ksk.batch_import_rows (
    id                     UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    batch_job_id           UUID        NOT NULL REFERENCES ksk.batch_import_jobs(id) ON DELETE CASCADE,
    row_number             INT         NOT NULL CHECK (row_number > 0),
    raw_payload_json       JSONB       NOT NULL,
    status                 VARCHAR(20) NOT NULL,
    validation_errors_json JSONB,
    created_exam_case_id   UUID        UNIQUE REFERENCES ksk.exam_cases(id) ON DELETE SET NULL,
    CONSTRAINT uq_batch_row_no UNIQUE (batch_job_id, row_number),
    CONSTRAINT ck_batch_row_status CHECK (status IN ('VALID', 'INVALID', 'IMPORTED', 'SKIPPED_DUPLICATE'))
);

CREATE TABLE ksk.vital_signs (
    id                      UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    exam_case_id            UUID         NOT NULL UNIQUE REFERENCES ksk.exam_cases(id) ON DELETE RESTRICT,
    height_cm               NUMERIC(5,1) CHECK (height_cm IS NULL OR height_cm BETWEEN 25.0 AND 250.0),
    weight_kg               NUMERIC(5,1) CHECK (weight_kg IS NULL OR weight_kg BETWEEN 0.5 AND 350.0),
    bmi                     NUMERIC(6,1) GENERATED ALWAYS AS (
                                CASE
                                    WHEN height_cm IS NOT NULL AND weight_kg IS NOT NULL
                                    THEN ROUND((weight_kg / ((height_cm / 100.0) * (height_cm / 100.0)))::numeric, 1)
                                    ELSE NULL
                                END
                            ) STORED,
    pulse_rate              SMALLINT     CHECK (pulse_rate IS NULL OR pulse_rate BETWEEN 30 AND 240),
    systolic_bp             SMALLINT     CHECK (systolic_bp IS NULL OR systolic_bp BETWEEN 40 AND 280),
    diastolic_bp            SMALLINT     CHECK (diastolic_bp IS NULL OR diastolic_bp BETWEEN 20 AND 180),
    respiratory_rate        SMALLINT     CHECK (respiratory_rate IS NULL OR respiratory_rate BETWEEN 6 AND 120),
    temperature_c           NUMERIC(4,1) CHECK (temperature_c IS NULL OR temperature_c BETWEEN 30.0 AND 45.0),
    physical_classification SMALLINT     CHECK (physical_classification IS NULL OR physical_classification BETWEEN 1 AND 5),
    extra_metrics_json      JSONB,
    recorded_by             UUID         NOT NULL REFERENCES iam.practitioners(id) ON DELETE RESTRICT,
    recorded_at             TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    updated_at              TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    row_version             INT          NOT NULL DEFAULT 1,
    CONSTRAINT ck_vitals_bp_logic CHECK (
        (systolic_bp IS NULL AND diastolic_bp IS NULL)
        OR (systolic_bp IS NOT NULL AND diastolic_bp IS NOT NULL AND systolic_bp > diastolic_bp)
    ),
    CONSTRAINT ck_vitals_has_metric CHECK (
        num_nonnulls(height_cm, weight_kg, pulse_rate, systolic_bp, respiratory_rate, temperature_c) > 0
    )
);

CREATE TABLE ksk.station_executions (
    id                       UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    exam_case_id             UUID          NOT NULL REFERENCES ksk.exam_cases(id) ON DELETE RESTRICT,
    specialty_id             UUID          NOT NULL REFERENCES iam.specialties(id) ON DELETE RESTRICT,
    order_source             VARCHAR(25)   NOT NULL DEFAULT 'PACKAGE_MANDATORY',
    price_snapshot           NUMERIC(14,2) NOT NULL DEFAULT 0 CHECK (price_snapshot >= 0),
    is_required              BOOLEAN       NOT NULL DEFAULT TRUE,
    allow_exemption          BOOLEAN       NOT NULL DEFAULT FALSE,
    status                   VARCHAR(20)   NOT NULL DEFAULT 'PENDING',
    exemption_reason         TEXT,
    specialty_conclusion     TEXT,
    specialty_classification SMALLINT      CHECK (specialty_classification IS NULL OR specialty_classification BETWEEN 1 AND 5),
    has_abnormal_finding     BOOLEAN       NOT NULL DEFAULT FALSE,
    ordered_by               UUID          NOT NULL REFERENCES iam.user_accounts(id) ON DELETE RESTRICT,
    ordered_at               TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    practitioner_id          UUID          REFERENCES iam.practitioners(id) ON DELETE RESTRICT,
    started_at               TIMESTAMPTZ,
    completed_at             TIMESTAMPTZ,
    updated_at               TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    row_version              INT           NOT NULL DEFAULT 1,
    CONSTRAINT uq_station_case_specialty UNIQUE (exam_case_id, specialty_id),
    CONSTRAINT ck_station_source CHECK (order_source IN ('PACKAGE_MANDATORY', 'ON_DEMAND_SELECTED', 'DOCTOR_SUPPLEMENTAL')),
    CONSTRAINT ck_station_status CHECK (status IN ('PENDING', 'IN_PROGRESS', 'COMPLETED', 'EXEMPTED')),
    CONSTRAINT ck_station_exempt CHECK (
        status <> 'EXEMPTED' OR (
            allow_exemption = TRUE
            AND specialty_classification IS NULL
            AND practitioner_id IS NOT NULL
            AND exemption_reason IS NOT NULL
            AND length(trim(exemption_reason)) >= 5
        )
    ),
    CONSTRAINT ck_station_completed CHECK (
        status <> 'COMPLETED' OR (practitioner_id IS NOT NULL AND completed_at IS NOT NULL)
    )
);

CREATE INDEX ix_stations_specialty_queue ON ksk.station_executions (specialty_id, status);

CREATE TABLE ksk.clinical_observations (
    id                   UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    station_execution_id UUID        NOT NULL REFERENCES ksk.station_executions(id) ON DELETE RESTRICT,
    parameter_def_id     UUID        NOT NULL REFERENCES catalog.clinical_parameter_defs(id) ON DELETE RESTRICT,
    value_numeric        NUMERIC(12,4),
    value_text           TEXT,
    value_bool           BOOLEAN,
    value_code           VARCHAR(64),
    abnormal_flag        VARCHAR(20) NOT NULL DEFAULT 'NORMAL',
    note                 TEXT,
    updated_at           TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT uq_obs_station_param UNIQUE (station_execution_id, parameter_def_id),
    CONSTRAINT ck_obs_flag CHECK (abnormal_flag IN ('NORMAL', 'LOW', 'HIGH', 'ABNORMAL', 'CRITICAL')),
    CONSTRAINT ck_obs_single_value CHECK (
        num_nonnulls(value_numeric, value_text, value_bool, value_code) = 1
    )
);

CREATE TABLE ksk.conclusion_versions (
    id                            UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    exam_case_id                  UUID        NOT NULL REFERENCES ksk.exam_cases(id) ON DELETE RESTRICT,
    version_no                    SMALLINT    NOT NULL CHECK (version_no > 0),
    is_current                    BOOLEAN     NOT NULL DEFAULT TRUE,
    supersedes_id                 UUID        UNIQUE,
    suggested_classification      SMALLINT    CHECK (suggested_classification IS NULL OR suggested_classification BETWEEN 1 AND 5),
    final_classification          SMALLINT    CHECK (final_classification IS NULL OR final_classification BETWEEN 1 AND 5),
    override_reason               TEXT,
    current_diseases_summary      TEXT,
    recommendations               TEXT,
    structured_conclusion_json    JSONB,
    amendment_reason              TEXT,
    rule_evaluation_snapshot_json JSONB       NOT NULL,
    concluded_by                  UUID        NOT NULL REFERENCES iam.practitioners(id) ON DELETE RESTRICT,
    approved_by                   UUID        REFERENCES iam.practitioners(id) ON DELETE RESTRICT,
    concluded_at                  TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CONSTRAINT uq_conclusion_ver UNIQUE (exam_case_id, version_no),
    CONSTRAINT uq_conclusion_case_id UNIQUE (exam_case_id, id),
    CONSTRAINT fk_conclusion_supersedes_same_case FOREIGN KEY (exam_case_id, supersedes_id)
        REFERENCES ksk.conclusion_versions (exam_case_id, id) ON DELETE RESTRICT,
    CONSTRAINT ck_conclusion_override CHECK (
        suggested_classification IS NULL
        OR final_classification IS NULL
        OR suggested_classification = final_classification
        OR (override_reason IS NOT NULL AND length(trim(override_reason)) >= 5)
    ),
    CONSTRAINT ck_conclusion_amendment CHECK (
        (version_no = 1 AND supersedes_id IS NULL AND amendment_reason IS NULL)
        OR
        (
            version_no > 1
            AND supersedes_id IS NOT NULL
            AND supersedes_id <> id
            AND amendment_reason IS NOT NULL
            AND length(trim(amendment_reason)) >= 10
        )
    )
);

CREATE UNIQUE INDEX uq_conclusion_single_current
    ON ksk.conclusion_versions (exam_case_id)
    WHERE is_current = TRUE;

CREATE TABLE ksk.integration_outbox (
    id           UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    event_type   VARCHAR(100) NOT NULL,
    aggregate_id UUID         NOT NULL,
    payload_json JSONB        NOT NULL,
    status       VARCHAR(20)  NOT NULL DEFAULT 'PENDING',
    retry_count  SMALLINT     NOT NULL DEFAULT 0 CHECK (retry_count >= 0),
    created_at   TIMESTAMPTZ  NOT NULL DEFAULT NOW(),
    processed_at TIMESTAMPTZ,
    CONSTRAINT ck_outbox_status CHECK (status IN ('PENDING', 'PROCESSED', 'FAILED'))
);

CREATE INDEX ix_outbox_pending ON ksk.integration_outbox (created_at) WHERE status = 'PENDING';

-- =====================================================================
-- 4. SCHEMA: BILLING (Satellite Light — Cách A, 0 Cross-Schema FKs)
-- =====================================================================
CREATE TABLE billing.payment_records (
    id             UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    exam_case_id   UUID          NOT NULL, -- Logical ref -> ksk.exam_cases(id)
    receipt_code   VARCHAR(40)   NOT NULL UNIQUE,
    payment_method VARCHAR(20)   NOT NULL,
    amount         NUMERIC(14,2) NOT NULL CHECK (amount >= 0),
    status         VARCHAR(20)   NOT NULL,
    confirmed_by   UUID          NOT NULL, -- Logical ref -> iam.user_accounts(id)
    confirmed_at   TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    CONSTRAINT ck_pay_method CHECK (payment_method IN ('CASH', 'BANK_TRANSFER', 'CORPORATE_DEBT')),
    CONSTRAINT ck_pay_status CHECK (status IN ('CONFIRMED', 'VOIDED'))
);

CREATE UNIQUE INDEX uq_billing_single_confirmed_case
    ON billing.payment_records (exam_case_id)
    WHERE status = 'CONFIRMED';

-- =====================================================================
-- 5. SCHEMA: DIAGNOSTICS (Satellite Light — 0 Cross-Schema FKs)
-- =====================================================================
CREATE TABLE diagnostics.diagnostic_services (
    id               UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    service_code     VARCHAR(40)   NOT NULL UNIQUE,
    service_name     VARCHAR(200)  NOT NULL,
    category         VARCHAR(20)   NOT NULL,
    result_data_type VARCHAR(20)   NOT NULL,
    unit             VARCHAR(30),
    ref_min_male     NUMERIC(12,4),
    ref_max_male     NUMERIC(12,4),
    ref_min_female   NUMERIC(12,4),
    ref_max_female   NUMERIC(12,4),
    ref_text_normal  VARCHAR(120),
    default_price    NUMERIC(14,2) NOT NULL DEFAULT 0 CHECK (default_price >= 0),
    is_active        BOOLEAN       NOT NULL DEFAULT TRUE,
    CONSTRAINT ck_diag_cat CHECK (category IN ('HEMATOLOGY', 'BIOCHEMISTRY', 'URINALYSIS', 'IMAGING')),
    CONSTRAINT ck_diag_type CHECK (result_data_type IN ('NUMERIC', 'TEXT', 'ENUM', 'PANEL_JSON')),
    CONSTRAINT ck_diag_ref_male CHECK (ref_min_male IS NULL OR ref_max_male IS NULL OR ref_max_male >= ref_min_male),
    CONSTRAINT ck_diag_ref_female CHECK (ref_min_female IS NULL OR ref_max_female IS NULL OR ref_max_female >= ref_min_female)
);

CREATE TABLE diagnostics.diagnostic_orders (
    id                      UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    exam_case_id            UUID          NOT NULL, -- Logical ref -> ksk.exam_cases(id)
    ordered_from_station_id UUID,                   -- Logical ref -> ksk.station_executions(id)
    diagnostic_service_id   UUID          NOT NULL REFERENCES diagnostics.diagnostic_services(id) ON DELETE RESTRICT,
    service_name_snapshot   VARCHAR(200)  NOT NULL,
    price_snapshot          NUMERIC(14,2) NOT NULL DEFAULT 0 CHECK (price_snapshot >= 0),
    unit_snapshot           VARCHAR(30),
    ref_range_snapshot      VARCHAR(150),
    order_source            VARCHAR(25)   NOT NULL,
    is_required             BOOLEAN       NOT NULL DEFAULT TRUE,
    status                  VARCHAR(20)   NOT NULL DEFAULT 'ORDERED',
    result_numeric          NUMERIC(12,4),
    result_text             TEXT,
    result_details_json     JSONB,
    abnormal_flag           VARCHAR(20)   NOT NULL DEFAULT 'NORMAL',
    attachment_url          TEXT,
    ordered_by              UUID          NOT NULL, -- Logical ref -> iam.user_accounts(id)
    ordered_at              TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    resulted_by             UUID,                   -- Logical ref -> iam.practitioners(id)
    resulted_at             TIMESTAMPTZ,
    updated_at              TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    row_version             INT           NOT NULL DEFAULT 1,
    CONSTRAINT ck_diag_source CHECK (order_source IN (
        'PACKAGE_MANDATORY', 'ON_DEMAND_SELECTED', 'DOCTOR_SUPPLEMENTAL'
    )),
    CONSTRAINT ck_diag_status CHECK (status IN ('ORDERED', 'RESULTED', 'CANCELLED')),
    CONSTRAINT ck_diag_flag CHECK (abnormal_flag IN ('NORMAL', 'LOW', 'HIGH', 'ABNORMAL', 'CRITICAL')),
    CONSTRAINT ck_diag_resulted CHECK (
        status <> 'RESULTED' OR (
            resulted_by IS NOT NULL
            AND resulted_at IS NOT NULL
            AND (result_numeric IS NOT NULL OR result_text IS NOT NULL OR result_details_json IS NOT NULL)
            AND (result_numeric IS NULL OR ref_range_snapshot IS NOT NULL)
        )
    )
);

CREATE UNIQUE INDEX uq_diag_order_pending
    ON diagnostics.diagnostic_orders (exam_case_id, diagnostic_service_id)
    WHERE status = 'ORDERED';

CREATE INDEX ix_diag_orders_case ON diagnostics.diagnostic_orders (exam_case_id, status);
CREATE INDEX ix_diag_orders_station ON diagnostics.diagnostic_orders (ordered_from_station_id)
    WHERE ordered_from_station_id IS NOT NULL;

-- =====================================================================
-- 6. SCHEMA: AUDIT (Immutable Compliance Trail)
-- =====================================================================
CREATE TABLE audit.audit_logs (
    id              BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    actor_user_id   UUID          NOT NULL,
    actor_roles     VARCHAR(40)[] NOT NULL,
    action          VARCHAR(64)   NOT NULL,
    entity_schema   VARCHAR(30)   NOT NULL,
    entity_name     VARCHAR(64)   NOT NULL,
    entity_id       UUID          NOT NULL,
    reason          TEXT,
    before_snapshot JSONB,
    after_snapshot  JSONB,
    trace_id        VARCHAR(64),
    ip_address      INET,
    occurred_at     TIMESTAMPTZ   NOT NULL DEFAULT NOW(),
    CONSTRAINT ck_audit_actor_roles CHECK (
        cardinality(actor_roles) >= 1 AND array_position(actor_roles, NULL) IS NULL
    )
);

CREATE INDEX ix_audit_entity ON audit.audit_logs (entity_schema, entity_name, entity_id, occurred_at DESC);
CREATE INDEX ix_audit_occurred_at ON audit.audit_logs (occurred_at DESC);

-- =====================================================================
-- 7. TRIGGERS & INTEGRITY GUARDS
-- =====================================================================

-- 7.1. IAM: Khóa cây chuyên khoa đúng 2 cấp (Cha -> Con lá) cả hai chiều
CREATE OR REPLACE FUNCTION iam.validate_specialty_hierarchy()
RETURNS TRIGGER AS $$
DECLARE
    v_parent_is_leaf BOOLEAN;
    v_parent_parent  UUID;
BEGIN
    IF NEW.parent_specialty_id IS NOT NULL THEN
        SELECT is_leaf, parent_specialty_id
          INTO v_parent_is_leaf, v_parent_parent
          FROM iam.specialties
         WHERE id = NEW.parent_specialty_id;

        IF v_parent_is_leaf IS DISTINCT FROM FALSE OR v_parent_parent IS NOT NULL THEN
            RAISE EXCEPTION 'Parent specialty (%) must be a root non-leaf specialty', NEW.parent_specialty_id;
        END IF;
    END IF;

    IF TG_OP = 'UPDATE' AND OLD.is_leaf = FALSE AND NEW.is_leaf = TRUE THEN
        IF EXISTS (SELECT 1 FROM iam.specialties WHERE parent_specialty_id = NEW.id) THEN
            RAISE EXCEPTION 'Cannot mark specialty (%) as leaf while child specialties exist', NEW.id;
        END IF;
    END IF;

    IF TG_OP = 'UPDATE' AND OLD.is_leaf = TRUE AND NEW.is_leaf = FALSE THEN
        IF EXISTS (SELECT 1 FROM ksk.station_executions WHERE specialty_id = NEW.id)
           OR EXISTS (SELECT 1 FROM catalog.clinical_parameter_defs WHERE specialty_id = NEW.id)
           OR EXISTS (SELECT 1 FROM catalog.service_package_items WHERE specialty_id = NEW.id)
        THEN
            RAISE EXCEPTION 'Cannot convert specialty (%) to non-leaf while referenced by clinical data', NEW.id;
        END IF;
    END IF;

    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_specialty_hierarchy_guard
    BEFORE INSERT OR UPDATE OF parent_specialty_id, is_leaf ON iam.specialties
    FOR EACH ROW EXECUTE FUNCTION iam.validate_specialty_hierarchy();

-- 7.2. CATALOG: Khóa bất biến template khi đã ACTIVE / RETIRED
CREATE OR REPLACE FUNCTION catalog.prevent_locked_template_mutation()
RETURNS TRIGGER AS $$
BEGIN
    IF TG_OP = 'DELETE' THEN
        IF OLD.status <> 'DRAFT' THEN
            RAISE EXCEPTION 'Cannot delete exam_template_versions (%) with status %', OLD.id, OLD.status;
        END IF;
        RETURN OLD;
    END IF;

    IF OLD.status <> 'DRAFT' THEN
        IF OLD.status = 'RETIRED' THEN
            RAISE EXCEPTION 'RETIRED template_version (%) is strictly immutable', OLD.id;
        END IF;

        IF (NEW.form_code, NEW.version_no, NEW.min_age_years, NEW.max_age_years, NEW.conclusion_mode, NEW.effective_from)
           IS DISTINCT FROM
           (OLD.form_code, OLD.version_no, OLD.min_age_years, OLD.max_age_years, OLD.conclusion_mode, OLD.effective_from)
        THEN
            RAISE EXCEPTION 'Cannot modify structural fields of ACTIVE template_version (%). Clone to version_no + 1.', OLD.id;
        END IF;

        IF NEW.status NOT IN ('ACTIVE', 'RETIRED') THEN
            RAISE EXCEPTION 'ACTIVE template_version (%) can only transition to RETIRED', OLD.id;
        END IF;
    END IF;

    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_template_version_immutability
    BEFORE UPDATE OR DELETE ON catalog.exam_template_versions
    FOR EACH ROW EXECUTE FUNCTION catalog.prevent_locked_template_mutation();

-- 7.3. CATALOG: Khóa tham số khi template <> DRAFT & ép specialty_id phải là khoa lá
CREATE OR REPLACE FUNCTION catalog.validate_and_lock_clinical_param()
RETURNS TRIGGER AS $$
DECLARE
    v_status  VARCHAR(20);
    v_is_leaf BOOLEAN;
BEGIN
    IF TG_OP IN ('UPDATE', 'DELETE') THEN
        SELECT status INTO v_status FROM catalog.exam_template_versions WHERE id = OLD.template_version_id;
        IF v_status IS DISTINCT FROM 'DRAFT' THEN
            RAISE EXCEPTION 'Cannot % clinical_parameter_defs on template_version (%) with status %',
                TG_OP, OLD.template_version_id, v_status;
        END IF;
    END IF;

    IF TG_OP IN ('INSERT', 'UPDATE') THEN
        SELECT status INTO v_status FROM catalog.exam_template_versions WHERE id = NEW.template_version_id;
        IF v_status IS DISTINCT FROM 'DRAFT' THEN
            RAISE EXCEPTION 'Cannot % clinical_parameter_defs into template_version (%) with status %',
                TG_OP, NEW.template_version_id, v_status;
        END IF;

        SELECT is_leaf INTO v_is_leaf FROM iam.specialties WHERE id = NEW.specialty_id;
        IF v_is_leaf IS DISTINCT FROM TRUE THEN
            RAISE EXCEPTION 'clinical_parameter_defs.specialty_id (%) must reference a leaf specialty', NEW.specialty_id;
        END IF;

        RETURN NEW;
    END IF;

    RETURN OLD;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_clinical_param_guard
    BEFORE INSERT OR UPDATE OR DELETE ON catalog.clinical_parameter_defs
    FOR EACH ROW EXECUTE FUNCTION catalog.validate_and_lock_clinical_param();

-- 7.4. CATALOG: Chặn gắn chuyên khoa cha vào gói khám
CREATE OR REPLACE FUNCTION catalog.validate_pkg_item_leaf()
RETURNS TRIGGER AS $$
DECLARE
    v_is_leaf BOOLEAN;
BEGIN
    IF NEW.specialty_id IS NOT NULL THEN
        SELECT is_leaf INTO v_is_leaf FROM iam.specialties WHERE id = NEW.specialty_id;
        IF v_is_leaf IS DISTINCT FROM TRUE THEN
            RAISE EXCEPTION 'service_package_items.specialty_id (%) must reference a leaf specialty', NEW.specialty_id;
        END IF;
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_pkg_item_leaf_guard
    BEFORE INSERT OR UPDATE OF specialty_id ON catalog.service_package_items
    FOR EACH ROW EXECUTE FUNCTION catalog.validate_pkg_item_leaf();

-- 7.5. KSK: Khóa sinh hiệu theo trạng thái hồ sơ (cấm ghi khi REGISTERED / LOCKED / CANCELLED)
CREATE OR REPLACE FUNCTION ksk.guard_vitals_case_state()
RETURNS TRIGGER AS $$
DECLARE
    v_case_id     UUID;
    v_case_status VARCHAR(30);
BEGIN
    v_case_id := CASE WHEN TG_OP = 'DELETE' THEN OLD.exam_case_id ELSE NEW.exam_case_id END;
    SELECT status INTO v_case_status FROM ksk.exam_cases WHERE id = v_case_id;

    IF v_case_status NOT IN ('IN_PROGRESS', 'READY_FOR_CONCLUSION', 'AMENDED') THEN
        RAISE EXCEPTION 'Cannot % vital_signs when exam_case (%) is %', TG_OP, v_case_id, v_case_status;
    END IF;

    RETURN CASE WHEN TG_OP = 'DELETE' THEN OLD ELSE NEW END;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_vitals_case_state_guard
    BEFORE INSERT OR UPDATE OR DELETE ON ksk.vital_signs
    FOR EACH ROW EXECUTE FUNCTION ksk.guard_vitals_case_state();

-- 7.6. KSK: Khóa trạm khám theo khoa lá, trạng thái hồ sơ & chặn EXEMPTED khi có dữ liệu mồ côi
CREATE OR REPLACE FUNCTION ksk.guard_station_integrity()
RETURNS TRIGGER AS $$
DECLARE
    v_case_id     UUID;
    v_case_status VARCHAR(30);
    v_is_leaf     BOOLEAN;
BEGIN
    v_case_id := CASE WHEN TG_OP = 'DELETE' THEN OLD.exam_case_id ELSE NEW.exam_case_id END;
    SELECT status INTO v_case_status FROM ksk.exam_cases WHERE id = v_case_id;

    IF v_case_status IN ('CONCLUDED_LOCKED', 'CANCELLED') THEN
        RAISE EXCEPTION 'Cannot % station_executions when exam_case (%) is %', TG_OP, v_case_id, v_case_status;
    END IF;

    IF TG_OP = 'DELETE' THEN
        IF OLD.status <> 'PENDING' THEN
            RAISE EXCEPTION 'Cannot delete station_executions (%) with status %', OLD.id, OLD.status;
        END IF;
        RETURN OLD;
    END IF;

    SELECT is_leaf INTO v_is_leaf FROM iam.specialties WHERE id = NEW.specialty_id;
    IF v_is_leaf IS DISTINCT FROM TRUE THEN
        RAISE EXCEPTION 'station_executions.specialty_id (%) must reference a leaf specialty', NEW.specialty_id;
    END IF;

    IF v_case_status = 'REGISTERED' AND NEW.status <> 'PENDING' THEN
        RAISE EXCEPTION 'Station (%) cannot transition to % while exam_case (%) is REGISTERED',
            NEW.id, NEW.status, v_case_id;
    END IF;

    IF TG_OP = 'UPDATE' AND NEW.status = 'EXEMPTED' THEN
        IF EXISTS (SELECT 1 FROM ksk.clinical_observations WHERE station_execution_id = NEW.id) THEN
            RAISE EXCEPTION 'Cannot mark station (%) as EXEMPTED while clinical_observations exist', NEW.id;
        END IF;
    END IF;

    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_station_integrity_guard
    BEFORE INSERT OR UPDATE OR DELETE ON ksk.station_executions
    FOR EACH ROW EXECUTE FUNCTION ksk.guard_station_integrity();

-- 7.7. KSK: Khóa chéo toàn diện dữ liệu lâm sàng (trạng thái, khoa, mẫu, giới tính, kiểu, biên, ENUM)
CREATE OR REPLACE FUNCTION ksk.validate_observation_integrity()
RETURNS TRIGGER AS $$
DECLARE
    v_target_station UUID;
    v_station_spec   UUID;
    v_station_status VARCHAR(20);
    v_case_tpl       UUID;
    v_case_status    VARCHAR(30);
    v_patient_gender VARCHAR(10);
    v_param_spec     UUID;
    v_param_tpl      UUID;
    v_param_type     VARCHAR(20);
    v_param_gender   VARCHAR(10);
    v_enum_opts      JSONB;
    v_valid_min      NUMERIC(12,4);
    v_valid_max      NUMERIC(12,4);
BEGIN
    v_target_station := CASE WHEN TG_OP = 'DELETE' THEN OLD.station_execution_id ELSE NEW.station_execution_id END;

    SELECT se.specialty_id, se.status, ec.template_version_id, ec.status, p.gender
      INTO v_station_spec, v_station_status, v_case_tpl, v_case_status, v_patient_gender
      FROM ksk.station_executions se
      JOIN ksk.exam_cases ec ON ec.id = se.exam_case_id
      JOIN ksk.patients p ON p.id = ec.patient_id
     WHERE se.id = v_target_station;

    IF v_case_status NOT IN ('IN_PROGRESS', 'READY_FOR_CONCLUSION', 'AMENDED') THEN
        RAISE EXCEPTION 'Cannot % clinical_observations when exam_case status is %', TG_OP, v_case_status;
    END IF;

    IF v_station_status = 'EXEMPTED' THEN
        RAISE EXCEPTION 'Cannot % clinical_observations on EXEMPTED station (%)', TG_OP, v_target_station;
    END IF;

    IF TG_OP = 'DELETE' THEN
        RETURN OLD;
    END IF;

    SELECT specialty_id, template_version_id, data_type, applicable_gender, enum_options_json, valid_min, valid_max
      INTO v_param_spec, v_param_tpl, v_param_type, v_param_gender, v_enum_opts, v_valid_min, v_valid_max
      FROM catalog.clinical_parameter_defs
     WHERE id = NEW.parameter_def_id;

    IF v_param_spec <> v_station_spec OR v_param_tpl <> v_case_tpl THEN
        RAISE EXCEPTION 'Parameter (%) does not belong to station specialty (%) or case template (%)',
            NEW.parameter_def_id, v_station_spec, v_case_tpl;
    END IF;

    IF v_param_gender <> 'ALL' AND v_param_gender <> v_patient_gender THEN
        RAISE EXCEPTION 'Parameter (%) is restricted to gender %, cannot apply to patient gender %',
            NEW.parameter_def_id, v_param_gender, v_patient_gender;
    END IF;

    IF (v_param_type = 'NUMERIC' AND NEW.value_numeric IS NULL)
       OR (v_param_type = 'TEXT' AND NEW.value_text IS NULL)
       OR (v_param_type = 'BOOLEAN' AND NEW.value_bool IS NULL)
       OR (v_param_type = 'ENUM' AND NEW.value_code IS NULL)
    THEN
        RAISE EXCEPTION 'Observation value column does not match parameter data_type (%)', v_param_type;
    END IF;

    IF v_param_type = 'NUMERIC' THEN
        IF (v_valid_min IS NOT NULL AND NEW.value_numeric < v_valid_min)
           OR (v_valid_max IS NOT NULL AND NEW.value_numeric > v_valid_max)
        THEN
            RAISE EXCEPTION 'Numeric value (%) out of valid bounds [%, %]',
                NEW.value_numeric, v_valid_min, v_valid_max;
        END IF;
    ELSIF v_param_type = 'ENUM' THEN
        IF NOT EXISTS (
            SELECT 1
            FROM jsonb_array_elements(v_enum_opts) AS opt
            WHERE (jsonb_typeof(opt) = 'object' AND opt->>'code' = NEW.value_code)
               OR (jsonb_typeof(opt) = 'string' AND opt #>> '{}' = NEW.value_code)
        ) THEN
            RAISE EXCEPTION 'ENUM value_code (%) is not in allowed options %', NEW.value_code, v_enum_opts;
        END IF;
    END IF;

    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_obs_validate_integrity
    BEFORE INSERT OR UPDATE OR DELETE ON ksk.clinical_observations
    FOR EACH ROW EXECUTE FUNCTION ksk.validate_observation_integrity();

-- 7.8. KSK: Bất biến cứng trên phiên bản kết luận (cấm DELETE, chỉ cho is_current TRUE -> FALSE)
CREATE OR REPLACE FUNCTION ksk.prevent_conclusion_tampering()
RETURNS TRIGGER AS $$
BEGIN
    IF TG_OP = 'DELETE' THEN
        RAISE EXCEPTION 'ksk.conclusion_versions is immutable (DELETE denied)';
    END IF;

    IF NOT (OLD.is_current = TRUE AND NEW.is_current = FALSE) THEN
        RAISE EXCEPTION 'ksk.conclusion_versions only allows transitioning is_current from TRUE to FALSE';
    END IF;

    IF (NEW.exam_case_id, NEW.version_no, NEW.supersedes_id, NEW.suggested_classification,
        NEW.final_classification, NEW.override_reason, NEW.current_diseases_summary,
        NEW.recommendations, NEW.structured_conclusion_json, NEW.amendment_reason,
        NEW.rule_evaluation_snapshot_json, NEW.concluded_by, NEW.approved_by, NEW.concluded_at)
       IS DISTINCT FROM
       (OLD.exam_case_id, OLD.version_no, OLD.supersedes_id, OLD.suggested_classification,
        OLD.final_classification, OLD.override_reason, OLD.current_diseases_summary,
        OLD.recommendations, OLD.structured_conclusion_json, OLD.amendment_reason,
        OLD.rule_evaluation_snapshot_json, OLD.concluded_by, OLD.approved_by, OLD.concluded_at)
    THEN
        RAISE EXCEPTION 'Cannot alter historical fields of ksk.conclusion_versions (%)', OLD.id;
    END IF;

    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_conclusion_immutability
    BEFORE UPDATE OR DELETE ON ksk.conclusion_versions
    FOR EACH ROW EXECUTE FUNCTION ksk.prevent_conclusion_tampering();

-- 7.9. AUDIT: Chặn UPDATE / DELETE / TRUNCATE (kết hợp tách DB Role khi triển khai)
CREATE OR REPLACE FUNCTION audit.prevent_audit_modification()
RETURNS TRIGGER AS $$
BEGIN
    RAISE EXCEPTION 'audit.audit_logs is strictly append-only (operation % denied)', TG_OP;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_audit_immutable_row
    BEFORE UPDATE OR DELETE ON audit.audit_logs
    FOR EACH ROW EXECUTE FUNCTION audit.prevent_audit_modification();

CREATE TRIGGER trg_audit_immutable_truncate
    BEFORE TRUNCATE ON audit.audit_logs
    FOR EACH STATEMENT EXECUTE FUNCTION audit.prevent_audit_modification();