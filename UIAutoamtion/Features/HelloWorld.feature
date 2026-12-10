Feature: Hello World page
    Learn the Feature, Steps, Page Object, and Selenium execution flow.

    @hello @ui
    Scenario: Display Hello World after the page is ready
        Given the local Hello World page is open
        When I wait for the page and message to be ready
        Then the message should be "Hello World"
