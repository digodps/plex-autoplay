# Spec: trace scan modes

## ADDED Requirements

### Requirement: The user SHALL be able to select a scan mode before starting a synchronization on the Trace screen.

- **SHALL** display a dropdown with the label "Modo de scan"
- **SHALL** offer the options: "Padrão (All)", "Forçar tudo (Force)", "Sem marcadores (Delta)", "Marcadores faltantes (Partial)"
- **SHALL** default to "Padrão (All)"

#### Scenario: Dropdown visible in empty state
- **GIVEN** the user is on the Trace screen
- **AND** no sync is running
- **WHEN** the user looks at the interface
- **THEN** the scan mode dropdown is visible with the label and 4 options

### Requirement: The Default mode SHALL process all episodes, skipping only those with both intro and credits markers.

- **SHALL** skip episodes that have both intro AND credits markers
- **SHALL** process all other episodes normally

#### Scenario: Default mode skips completed episodes
- **GIVEN** the scan mode is "Padrão (All)"
- **AND** an episode has both intro AND credits markers
- **WHEN** the sync starts
- **THEN** the episode is skipped

#### Scenario: Default mode processes incomplete episodes
- **GIVEN** the scan mode is "Padrão (All)"
- **AND** an episode has only intro marker (no credits)
- **WHEN** the sync starts
- **THEN** the episode is processed

### Requirement: The ForceAll mode SHALL ignore existing markers and reprocess all episodes.

- **SHALL** skip no episodes regardless of existing markers
- **SHALL** run marker detection for every episode

#### Scenario: ForceAll skips no episodes
- **GIVEN** the scan mode is "Forçar tudo (Force)"
- **AND** an episode has both intro AND credits markers
- **WHEN** the sync starts
- **THEN** the episode is processed again (markers detected anew)

### Requirement: The DeltaOnly mode SHALL process only episodes without any markers.

- **SHALL** skip episodes that have intro OR credits (partial)
- **SHALL** skip episodes that have both markers
- **SHALL** process only episodes without any markers

#### Scenario: DeltaOnly processes only unmarked episodes
- **GIVEN** the scan mode is "Sem marcadores (Delta)"
- **AND** an episode has no intro AND no credits
- **WHEN** the sync starts
- **THEN** the episode is processed

#### Scenario: DeltaOnly skips episodes with any marker
- **GIVEN** the scan mode is "Sem marcadores (Delta)"
- **AND** an episode has only intro marker
- **WHEN** the sync starts
- **THEN** the episode is skipped

### Requirement: The PartialOnly mode SHALL process only episodes with partial markers.

- **SHALL** skip episodes without any markers
- **SHALL** skip episodes with both markers
- **SHALL** process episodes with exactly one marker (intro only OR credits only)

#### Scenario: PartialOnly processes episodes with one marker
- **GIVEN** the scan mode is "Marcadores faltantes (Partial)"
- **AND** an episode has only intro marker (no credits)
- **WHEN** the sync starts
- **THEN** the episode is processed

#### Scenario: PartialOnly skips episodes without markers
- **GIVEN** the scan mode is "Marcadores faltantes (Partial)"
- **AND** an episode has no intro AND no credits
- **WHEN** the sync starts
- **THEN** the episode is skipped

### Requirement: The POST /api/sync/run endpoint SHALL accept a ScanMode field in the request body.

- **SHALL** map valid ScanMode values to the corresponding ScanForceMode enum
- **SHALL** default to ScanForceMode.Default when ScanMode is missing or invalid
- **SHALL** be backward compatible: missing ScanMode produces the same behavior as existing clients

#### Scenario: ScanMode sent to API
- **GIVEN** the user selects "Forçar tudo (Force)"
- **AND** clicks "Nova Sincronização"
- **WHEN** the sync is initiated
- **THEN** the API receives `{"Mode": "All", "ScanMode": "ForceAll"}`

#### Scenario: Missing ScanMode defaults to Default
- **GIVEN** a client sends `{"Mode": "All"}` without ScanMode
- **WHEN** the sync is initiated
- **THEN** the sync executes in Default mode (same as existing behavior)

### Requirement: The scan mode dropdown SHALL be hidden during sync execution.

- **SHALL** not be visible when a sync is running
- **SHALL** only appear in the empty state (no active trace)

#### Scenario: Dropdown hidden when trace active
- **GIVEN** a sync is in progress
- **WHEN** the user looks at the interface
- **THEN** the scan mode dropdown is not rendered
