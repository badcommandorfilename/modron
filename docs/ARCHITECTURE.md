# Modron Architecture

## 1. Purpose

Modron is a web application that presents real life tasks as a role playing game.
A household forms a party. Each household member has a character. Characters
complete quests, gain experience, raise skills, earn reputation and unlock
rewards.

This document records the structure of the system and the decisions that let us
replace external services later. It does not describe game rules. See
[GAME_DESIGN.md](GAME_DESIGN.md) for the rules and
[CUSTOMER.md](CUSTOMER.md) for the target user.

## 2. Principles

1. The domain layer holds all rules. It references no framework and no
   external service.
2. Every external service sits behind an interface that the application layer
   owns. The infrastructure layer supplies the implementation.
3. Game content is data, not code. Quests, skills, achievements and rewards are
   records that a party leader creates at run time.
4. Domain types are immutable records. Methods that apply rules are pure and
   return new values.
5. The system fails fast. A missing required field raises an exception. The
   system does not substitute a default value in silence.
6. No untyped bags. Use records and strongly typed identifiers instead of
   dictionaries for models.

## 3. Layers

```mermaid
graph TD
    Web[Modron.Web<br/>Blazor WebAssembly]
    Api[Modron.Api<br/>ASP.NET Core minimal API]
    Contracts[Modron.Contracts<br/>Data transfer objects]
    App[Modron.Application<br/>Services and ports]
    Domain[Modron.Domain<br/>Rules and entities]
    Mem[Modron.Infrastructure.InMemory]
    Fire[Modron.Infrastructure.Firestore]

    Web --> Contracts
    Api --> Contracts
    Api --> App
    Api --> Mem
    Api --> Fire
    App --> Domain
    Mem --> App
    Fire --> App
```

Reference rules:

| Project | References | Notes |
| --- | --- | --- |
| Modron.Domain | none | Rules, entities, value objects |
| Modron.Application | Domain | Services and port interfaces |
| Modron.Contracts | none | Records shared by client and server |
| Modron.Infrastructure.InMemory | Application | Local development and tests |
| Modron.Infrastructure.Firestore | Application | Cloud persistence |
| Modron.Api | Application, Contracts, both infrastructure projects | Composition root |
| Modron.Web | Contracts | Browser client, calls the API by HTTP |

The dependency direction never points from the domain to a framework. This lets
us test the rules without a database, a browser or a network.

## 4. Ports

The application layer declares these interfaces. Each one is a point where we
can substitute a different technology.

| Port | Responsibility | Local implementation | Target implementation |
| --- | --- | --- | --- |
| IPartyRepository | Read and write parties | In memory | Firestore |
| ICharacterRepository | Read and write characters | In memory | Firestore |
| IQuestDefinitionRepository | Read and write quest templates | In memory | Firestore |
| IQuestInstanceRepository | Read and write dated quest instances | In memory | Firestore |
| IAchievementRepository | Read and write achievement definitions and awards | In memory | Firestore |
| IUnitOfWork | Group writes into one commit | No operation | Firestore batch |
| IClock | Supply the current instant and the party time zone | Fake clock | System clock |
| IIdentityContext | Supply the signed in account and its party | Fake principal | Google OpenID Connect |
| IReminderScheduler | Report which quests are due or late | In process | Cloud Scheduler and Gmail |
| ITaskSyncProvider | Mirror quests to an external task list | Not implemented | Google Tasks |

The last two ports have no cloud implementation in the first release. We declare
them now so that the later work does not change the application layer.

## 5. Hosting

### 5.1 Decision

The client is a Blazor WebAssembly application. It publishes to static files and
goes to Firebase Hosting. The API is an ASP.NET Core container on Cloud Run.
Data goes to Firestore in native mode.

### 5.2 Reason

1. The user relies on Gmail and Google Tasks. Google identity and Google APIs
   are simpler to use from inside Google Cloud.
2. Firebase Hosting, Cloud Run and Firestore all have a free allowance that
   suits one household.
3. Cloud Run scales to zero. A static client keeps the application usable while
   the API starts.
4. A WebAssembly client has no server side circuit. A cold start or a network
   break does not end the session, as it does with Blazor Server.

### 5.3 Cost to reverse

| Change | Effort | Reason |
| --- | --- | --- |
| Firebase Hosting to GitHub Pages or S3 | Low | The output is static files |
| Cloud Run to AWS App Runner or Azure Container Apps | Low | The API is a container |
| Firestore to PostgreSQL | Medium | New repository project only |
| Google identity to another provider | Medium | New IIdentityContext implementation |
| WebAssembly to Blazor Server | High | Component render mode and data access change |

## 6. Authentication

The API trusts a bearer token. In production the token is a Google OpenID
Connect identity token that the client obtains by an authorisation code flow
with PKCE.

For local development the API registers a development only scheme. The scheme
reads a header and builds a principal from it. The scheme registers only when
the environment is Development and a configuration flag is set. This keeps the
mock out of any deployed build.

A signed in account maps to exactly one party. A character does not need an
account. The party leader owns the characters of the child, the infant and the
grandparent. We can link a character to an account later without a data
migration, because the link is an optional field on the character.

## 7. Data model shape

Firestore stores documents in a tree. The party is the boundary of ownership and
of security.

```
parties/{partyId}
    characters/{characterId}
    questDefinitions/{questDefinitionId}
    questInstances/{yyyy-MM-dd}/items/{questInstanceId}
    achievementDefinitions/{achievementId}
    achievementAwards/{awardId}
```

A query never crosses a party boundary. This keeps the security rule simple:
an account may read and write below its own party document only.

## 8. Time and reset

All reset logic uses the party time zone, not the server time zone and not the
browser time zone. The domain receives the current instant and the zone from
IClock. No domain code calls DateTime.Now. Tests advance a fake clock to prove
the reset and the streak rules.

## 9. Testing strategy

| Suite | Scope | Dependencies |
| --- | --- | --- |
| Modron.Domain.Tests | Rules, formulas, streaks, resets | none |
| Modron.Application.Tests | User stories from CUSTOMER.md | In memory repositories, fake clock |
| Modron.Persistence.ContractTests | One suite run against every repository implementation | In memory, and the Firestore emulator |
| Modron.Api.Tests | Endpoints, authorisation, serialisation | Test host, mock auth |
| Modron.Web.Tests | Components | bUnit |

Test names use the Given, When, Then form. Every story in CUSTOMER.md has at
least one test in Modron.Application.Tests.

## 10. Scope of the first release

In scope:

1. Google sign in, and a mock sign in for local work.
2. Party and character creation for four character profiles.
3. Quest definitions that the leader writes at run time.
4. A daily and weekly quest board with reset and streaks.
5. Experience, character level, skill levels, reputation tracks and tokens.
6. Achievements that the leader writes at run time.
7. A reward shop with rewards that the leader writes at run time.
8. An in application reminder panel.
9. Persistence in Firestore.
10. A proven publish path.

Out of scope for the first release:

1. Gmail and Google Tasks synchronisation.
2. Email, push and mobile notifications.
3. Offline use. The application needs a network connection.
4. Quest chains and campaigns.
5. Leaderboards and comparison between households.
6. Automatic quest creation from text or from a calendar.

## 11. Open decisions

| Item | Current position |
| --- | --- |
| Target framework | net10.0, the version in the development container |
| Offline support | Not in the first release. Revisit after the user reports network trouble |
| Reminder delivery | In application only. IReminderScheduler holds the seam |
