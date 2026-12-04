## MODIFIED Requirements

### Requirement: Help is printed on request
`cader --help`, `-h`, `/h`, `-?` and `/?` SHALL print Cader's help to standard output and exit 0. The help SHALL describe Cader, say where to support it (`Buy me a slice of a Claude Max plan: https://buymeacoffee.com/simonvane`), list the `here` and `setup-terminal` commands with their descriptions, and list the help and version options. It SHALL NOT list the commands Cader runs for itself.

#### Scenario: Help
- **WHEN** the user runs cader --help
- **THEN** standard output holds the help with the here and setup-terminal commands, nothing is started, and the exit code is 0

#### Scenario: Help says where to support Cader
- **WHEN** the user runs cader --help
- **THEN** the description includes Buy me a slice of a Claude Max plan: https://buymeacoffee.com/simonvane

#### Scenario: Every help spelling
- **WHEN** the user runs cader with -h, /h, -? or /?
- **THEN** the same help is printed and the exit code is 0

#### Scenario: Plumbing stays out of the help
- **WHEN** the help is printed
- **THEN** it does not mention claim-tab

#### Scenario: Question mark on its own
- **WHEN** the user runs cader ?
- **THEN** it is a parse error with exit code 1

### Requirement: Each command explains itself
`--help`, `-h`, `/h`, `-?` or `/?` anywhere after `here` or `setup-terminal` SHALL print that command's usage, arguments and options with their descriptions to standard output, start or write nothing, and exit 0.

#### Scenario: Help for cader here
- **WHEN** the user runs cader here --help
- **THEN** standard output holds the usage of cader here with its name argument and its --description option and no --prompt, no session starts, and the exit code is 0

#### Scenario: Help after other arguments
- **WHEN** the user runs cader here fix-tests -h
- **THEN** the help for cader here is printed, no session starts, and the exit code is 0

#### Scenario: Help for setup-terminal
- **WHEN** the user runs cader setup-terminal -h
- **THEN** standard output holds the usage of cader setup-terminal with --sound, --session-sound, --yes and --remove, no file is written, and the exit code is 0

#### Scenario: A session called help
- **WHEN** the user runs cader here help in a trusted repository
- **THEN** a session named help starts, as for any other name

## ADDED Requirements

### Requirement: Options take the conventional syntax
An option's value SHALL be accepted after a space, an equals sign or a colon, `--` SHALL end the options so that what follows is taken as arguments, and an option that takes one value SHALL be refused when it is given twice.

#### Scenario: A joined value
- **WHEN** the user runs cader here fix-tests --description="Flaky orders suite" in a trusted repository
- **THEN** a session named fix-tests starts with the description Flaky orders suite

#### Scenario: A name that starts with a dash
- **WHEN** the user runs cader here -- -experiment in a trusted repository
- **THEN** a session named -experiment starts

#### Scenario: A repeated description
- **WHEN** the user runs cader here -d first -d second
- **THEN** it is a parse error with exit code 1, and no session starts

### Requirement: A name that looks like an option is refused without --
`cader here` SHALL refuse a name that starts with `-` unless `--` came before it: standard error SHALL name the token and say to put `--` before it to use it as a name, before any other parse error the command line has, the help for `cader here` SHALL follow, nothing SHALL start, and the exit code SHALL be 1.

#### Scenario: A mistyped option on its own
- **WHEN** the user runs cader here --descriptoin
- **THEN** standard error names --descriptoin and says to put -- before it, the help for cader here is shown, no session starts, and the exit code is 1

#### Scenario: A mistyped option followed by a value
- **WHEN** the user runs cader here -x x
- **THEN** standard error names -x and says to put -- before it, then names x as unrecognised, the help for cader here is shown, no session starts, and the exit code is 1

#### Scenario: A dash-led name on purpose
- **WHEN** the user runs cader here -- -experiment in a trusted repository
- **THEN** a session named -experiment starts

#### Scenario: The prompt option is gone
- **WHEN** the user runs cader here fix-tests -p "Fix the tests"
- **THEN** standard error names -p, no session starts, and the exit code is 1

## REMOVED Requirements

### Requirement: -- ends only Cader's own options
**Reason**: It existed so an opening prompt starting with `-` never reached Claude Code, which has no end-of-options marker; there is no opening prompt now. `--` still ends Cader's own options (Conventional option syntax is accepted).
**Migration**: None needed: Cader passes Claude Code only a session's name.

### Requirement: Conventional option syntax is accepted
**Reason**: Its examples used `--prompt`, which is gone; replaced by Options take the conventional syntax.
**Migration**: None needed.

### Requirement: A name that looks like an option needs --
**Reason**: Its dash-led prompt scenario no longer holds; replaced by A name that looks like an option is refused without --.
**Migration**: None needed.
