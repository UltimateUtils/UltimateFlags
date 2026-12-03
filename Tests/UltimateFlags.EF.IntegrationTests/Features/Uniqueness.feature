Feature: Uniqueness feature

Scenario: 1. Root flags with the same name are rejected by the DB

    When I insert the following flags directly into the DB
        | Id                                   | Name       | Key        | IsOn | Description | ParentId | CreatedAt                   | UpdatedAt                   | DeletedAt |
        | 01A1A968-05EA-7445-9702-95FFA353EA91 | MyBuilding | MyBuilding | TRUE | first       | <null>   | 2026-09-30 03:37:26.0661723 | 2026-09-30 03:37:26.0661723 | <null>    |
        | 01A1A968-05EA-7445-9702-95FFA353EA92 | MyBuilding | MyBuilding | TRUE | second      | <null>   | 2026-09-30 03:37:26.0661723 | 2026-09-30 03:37:26.0661723 | <null>    |
    Then the DB rejects the insert

Scenario: 2. Child flags with the same name under the same parent are rejected by the DB

    When I insert the following flags directly into the DB
        | Id                                   | Name       | Key                | IsOn | Description | ParentId                             | CreatedAt                   | UpdatedAt                   | DeletedAt |
        | 01A1A902-05EA-7445-9702-95FFA353EA91 | MyBuilding | MyBuilding         | TRUE | building    | <null>                               | 2026-09-30 03:37:26.0661723 | 2026-09-30 03:37:26.0661723 | <null>    |
        | 01A1A902-66A6-7189-A0DD-95C844F16121 | Floor23    | MyBuilding.Floor23 | TRUE | first       | 01A1A902-05EA-7445-9702-95FFA353EA91 | 2026-09-30 03:38:26.5139868 | 2026-09-30 03:38:26.5139868 | <null>    |
        | 01A1A902-66A6-7189-A0DD-95C844F16122 | Floor23    | MyBuilding.Floor23 | TRUE | second      | 01A1A902-05EA-7445-9702-95FFA353EA91 | 2026-09-30 03:38:26.5139868 | 2026-09-30 03:38:26.5139868 | <null>    |
    Then the DB rejects the insert

Scenario: 3. Flags with the same name under different parents are accepted by the DB

    When I insert the following flags directly into the DB
        | Id                                   | Name     | Key               | IsOn | Description | ParentId                             | CreatedAt                   | UpdatedAt                   | DeletedAt |
        | 01A1A903-05EA-7445-9702-95FFA353EA91 | BuildingA | BuildingA        | TRUE | a           | <null>                               | 2026-09-30 03:37:26.0661723 | 2026-09-30 03:37:26.0661723 | <null>    |
        | 01A1A903-05EA-7445-9702-95FFA353EA92 | BuildingB | BuildingB        | TRUE | b           | <null>                               | 2026-09-30 03:37:26.0661723 | 2026-09-30 03:37:26.0661723 | <null>    |
        | 01A1A903-66A6-7189-A0DD-95C844F16121 | Floor1    | BuildingA.Floor1 | TRUE | a1          | 01A1A903-05EA-7445-9702-95FFA353EA91 | 2026-09-30 03:38:26.5139868 | 2026-09-30 03:38:26.5139868 | <null>    |
        | 01A1A903-66A6-7189-A0DD-95C844F16122 | Floor1    | BuildingB.Floor1 | TRUE | b1          | 01A1A903-05EA-7445-9702-95FFA353EA92 | 2026-09-30 03:38:26.5139868 | 2026-09-30 03:38:26.5139868 | <null>    |
    Then no exception is thrown
