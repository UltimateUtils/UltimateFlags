Feature: IsOn Feature

Scenario Outline: 1. IsOn - deleted and non-existent flags in the chain are OFF

    When I call IsOn by key, '<Key>'
    Then the response is <IsOn>

Examples:
    | Key                                                | IsOn  |
    | MyBuilding                                         | TRUE  |
    | MyBuilding.Floor23                                 | FALSE |
    | MyBuilding.Floor23.Room2301                        | FALSE |
    | MyBuilding.Floor23.Room2304                        | FALSE |
    | MyBuilding.Floor24                                 | TRUE  |
    | MyBuilding.Floor24.Room2401                        | TRUE  |
    | MyBuilding.Floor24.Room2401.Table2401a             | TRUE  |
    | MyBuilding.Floor24.Room2402                        | TRUE  |
    | MyBuilding.Floor24.Room2403                        | FALSE |
    | MyBuilding.Floor24.Room2403.Table2403a             | FALSE |
    | MyBuilding.Floor24.Room2405                        | TRUE  |
    | MyBuilding.Floor25                                 | FALSE |
    | MyBuilding.Floor26.Room2602.Table2602d             | TRUE  |
    | NoSuchBuilding                                     | FALSE |
    | MyBuilding.NoSuchFloor                             | FALSE |
    | MyBuilding.NoSuchFloor.Room2401                    | FALSE |
    | MyBuilding.Floor24.Room2401.Table2401a.NoSuchChild | FALSE |

Scenario Outline: 2. IsOn cache - deleted and non-existent flags in the chain are OFF

    When I call IsOn cache by key, '<Key>'
    Then the response is <IsOn>

Examples:
    | Key                                                | IsOn  |
    | MyBuilding                                         | TRUE  |
    | MyBuilding.Floor23                                 | FALSE |
    | MyBuilding.Floor23.Room2301                        | FALSE |
    | MyBuilding.Floor23.Room2304                        | FALSE |
    | MyBuilding.Floor24                                 | TRUE  |
    | MyBuilding.Floor24.Room2401                        | TRUE  |
    | MyBuilding.Floor24.Room2401.Table2401a             | TRUE  |
    | MyBuilding.Floor24.Room2402                        | TRUE  |
    | MyBuilding.Floor24.Room2403                        | FALSE |
    | MyBuilding.Floor24.Room2403.Table2403a             | FALSE |
    | MyBuilding.Floor24.Room2405                        | TRUE  |
    | MyBuilding.Floor25                                 | FALSE |
    | MyBuilding.Floor26.Room2602.Table2602d             | TRUE  |
    | NoSuchBuilding                                     | FALSE |
    | MyBuilding.NoSuchFloor                             | FALSE |
    | MyBuilding.NoSuchFloor.Room2401                    | FALSE |
    | MyBuilding.Floor24.Room2401.Table2401a.NoSuchChild | FALSE |
