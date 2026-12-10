Feature: Purge Errors feature

# Purge tells a missing FLAG (FlagNotFound) apart from one that is not soft-deleted (FlagNotDeleted).

@BeforeScenarioResetBasicFlags
Scenario: 1. Purge Flag - Unknown Id

    When I try to purge the flag, 01A1A9FF-0000-7000-8000-000000000001
    Then FlagNotFound exception is thrown

@BeforeScenarioResetBasicFlags
Scenario: 2. Purge Flag Async - Unknown Id

    When I try to purge async the flag, 01A1A9FF-0000-7000-8000-000000000001
    Then FlagNotFound exception is thrown

@BeforeScenarioResetBasicFlags
Scenario: 3. Purge Flag - Not Deleted

    When I try to purge the flag, 01A1A96B-9FAF-76FB-9661-4360CEB07A73
    Then FlagNotDeleted exception is thrown
    And the flag, 01A1A96B-9FAF-76FB-9661-4360CEB07A73, still exists in the DB

@BeforeScenarioResetBasicFlags
Scenario: 4. Purge Flag Async - Not Deleted

    When I try to purge async the flag, 01A1A96B-9FAF-76FB-9661-4360CEB07A73
    Then FlagNotDeleted exception is thrown
    And the flag, 01A1A96B-9FAF-76FB-9661-4360CEB07A73, still exists in the DB
