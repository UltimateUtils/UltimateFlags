Feature: Save Failure feature

# A DB error that is not a duplicate must surface as the operation's ServerFault, with the DB error as its InnerException.
# Room2403 is soft-deleted directly in the DB while its children stay alive, so purging it violates the parent FK.

@BeforeScenarioResetBasicFlags
Scenario: 1. Purge Flag - DB error is kept as the inner exception

    Given only the flag, 01A1A96A-8CE3-727B-8E5A-83A132AD39AA, has been soft-deleted directly in the DB
    When I try to purge the flag, 01A1A96A-8CE3-727B-8E5A-83A132AD39AA
    Then FlagPurgeFailed exception is thrown with the DB error as its inner exception
    And the flag, 01A1A96A-8CE3-727B-8E5A-83A132AD39AA, still exists in the DB

@BeforeScenarioResetBasicFlags
Scenario: 2. Purge Flag Async - DB error is kept as the inner exception

    Given only the flag, 01A1A96A-8CE3-727B-8E5A-83A132AD39AA, has been soft-deleted directly in the DB
    When I try to purge async the flag, 01A1A96A-8CE3-727B-8E5A-83A132AD39AA
    Then FlagPurgeFailed exception is thrown with the DB error as its inner exception
    And the flag, 01A1A96A-8CE3-727B-8E5A-83A132AD39AA, still exists in the DB
