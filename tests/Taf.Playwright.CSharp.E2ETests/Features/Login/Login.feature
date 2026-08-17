Feature: Login
  As a registered user
  I want to log in with my account credentials
  So that I can access my account

  Scenario: A newly registered user can log in
    Given a new user account has been created via the API
    When I log in with that user's credentials
    Then I should see that user logged in
