# Modron Customer

This document describes the household that Modron is built for. The user stories
in section 4 are the source of the acceptance tests in
`tests/Modron.Application.Tests`. Each story has a stable identifier. A test
class refers to that identifier.

## 1. The party leader

Name in this document: Bren. Bren is the adult who runs the household.

| Property | Value |
| --- | --- |
| Condition | Severe attention deficit hyperactivity disorder |
| Motivation | Responds strongly to game structure. Played World of Warcraft for years |
| Strongest observed motivation | Daily quests with a visible reset and a visible reward |
| Second strongest | Profession skill lines, in particular cooking and fishing |
| Email and tasks | Gmail and Google Tasks |
| Device | Phone during the day, laptop in the evening |

### 1.1 How the condition shows in daily life

1. A task that is not visible does not exist. A list that needs opening and
   reading is not visible enough.
2. Starting is harder than finishing. A task needs a small, named first step.
3. A finished task gives no feeling of reward, so the next task gets no push
   from the last one. The application must supply that feeling.
4. Time is hard to judge. A deadline later today feels the same as a deadline
   next week.
5. A broken routine does not restart by itself. A missed day tends to end the
   whole routine.
6. A long list causes avoidance. A short list with a clear end causes action.

### 1.2 What this requires from the product

1. One screen shows what to do now, for the selected character, and nothing
   else.
2. Completion gives immediate, loud feedback. Experience, reputation, tokens, a
   level bar
   that moves.
3. A missed day reduces a streak but never hides or deletes the quest.
4. Progress accumulates in a place that cannot be lost, so effort feels
   permanent.
5. Household work for another person is visible as work, and is rewarded.

## 2. The other party members

| Character | Age | Life stage | Notes |
| --- | --- | --- | --- |
| Bren | adult | Adult | Leader. Owns the party. Creates content. Acts for any character |
| Daughter | 6 years | Child | Shows early signs of the same condition. No email account. Reads a little | 
| Son | 6 months | Infant | Cannot act. The leader records care work on the character |
| Father | 70 years | Elder | Lives in the household. Has some quests of his own, mostly medication and appointments |

Every one of these people also picks a class, from the archetypes in
[GAME_DESIGN.md](GAME_DESIGN.md) section 3.2. The class is the identity that the
person enjoys. The life stage is only about what the application allows. A six
month old child may be a Paragon.

Rules that follow from this table:

1. A character does not need an account. The party leader owns every character
   until a character is linked to an account.
2. Any party member who is signed in may act for any character in the party.
   The application records who acted, and for whom.
3. The infant life stage has no self service. Every quest on that character is
   completed by another character. The infant still holds a level, an inventory
   and a history, because the care work is real work and must be seen.
4. Every character uses the same screens. Anyone old enough to complete their
   own work is old enough to read the detail of it, so the application has one
   interface and no reduced variant.
5. A life stage may be changed as the person grows. Nothing is lost when it
   changes.

## 3. The real work of this household

This list is the seed content for the first release. It is data. The leader can
change it and add to it at run time. Nothing in this list is written into code.

| Work | Character | Cadence | Skill line |
| --- | --- | --- | --- |
| Pack the school lunchboxes | Bren | Daily, school days | Provisioning |
| Homework with the daughter | Bren | Daily, school days | Scholar |
| Cook the evening meal | Bren | Daily | Cooking |
| Wash the dishes | Bren | Daily | Housekeeping |
| Take medication | Bren | Daily | Apothecary |
| Collect the medication prescription | Bren | Monthly | Apothecary |
| Buy groceries | Bren | Weekly | Provisioning |
| Buy nappies and formula | Bren | Weekly | Provisioning |
| Pay the household bills | Bren | Monthly | Ledger |
| Answer the waiting email | Bren | Weekly | Ledger |
| Violin practice | Daughter | Daily | Scholar |
| Tidy the bedroom | Daughter | Daily | Housekeeping |
| Pack the schoolbag the night before | Daughter | Daily, school nights | Provisioning |
| Ready for school on time | Daughter | Daily, school days | Scholar |
| Feed and change | Son | Daily, several times | Apothecary |
| Take medication | Father | Daily | Apothecary |
| Do the yearly taxes | Anyone | Once, pick-up | Ledger |
| Buy the birthday present | Anyone | Once, pick-up | Provisioning |
| Deep clean the oven | Anyone | Once, pick-up | Housekeeping |

Cooking is the most important skill line. Bren enjoyed cooking and fishing
skill lines in games for years. A real cooking skill line that rises with each
meal turns a chore into the activity he already likes. Provisioning is the
shopping counterpart of fishing: gather the materials, then cook them.

## 4. User stories

Format: Given, When, Then. Each story is testable. The identifier is stable.

### CUS-01 Create the party on first sign in

Given a Google account that has no party
When the account signs in for the first time
Then the application creates one party owned by that account
And the party has no characters
And the application shows the character creation screen

### CUS-02 Create the leader character

Given a new party with no characters
When Bren creates a character named "Bren" with the Shepherd class, the adult life stage and the leader role
Then the party has one character
And the character is at level 1 with 0 experience
And every reputation track on the character is at Neutral with 0 points
And the character holds 0 tokens on every track
And every skill line on the character is at level 1 with 0 experience

### CUS-03 Create characters that have no account

Given a party where Bren is the leader
When Bren creates a character with the child life stage, a character with the infant life stage and a character with the elder life stage
Then the party holds four characters
And none of the three new characters is linked to an account
And the character with the infant life stage cannot be selected to act for itself

### CUS-04 Select a character before acting

Given a party with four characters
When Bren opens the application
Then the application shows the four characters, their classes and their levels
And no quest board is shown until a character is selected
And selecting the daughter shows the quest board of the daughter

### CUS-05 Author a daily quest at run time

Given Bren is signed in as the party leader
When Bren creates a quest definition named "Pack the school lunchboxes" with a daily cadence, the Provisioning skill line, 50 experience, 25 reputation and 1 token
Then the quest definition belongs to the party
And the quest appears on the daily board of the assigned character for today
And no application code was changed to add this quest

### CUS-06 Complete a daily quest and feel the reward

Given the quest "Cook the evening meal" is on the board of Bren for today and is not complete
When Bren completes the quest
Then the quest shows as complete for today
And the Cooking skill line gains the experience of the quest
And the Cooking reputation track gains the reputation of the quest
And Bren holds one more Chef's Mark
And the streak of the quest is 1
And the application reports the experience, the reputation, the tokens and any level or standing reached

### CUS-07 A daily quest returns after the reset

Given Bren completed "Wash the dishes" yesterday in the party time zone
When the clock passes the reset hour of the party
Then "Wash the dishes" is on the board again for today and is not complete
And the record of yesterday is kept

### CUS-08 A missed day breaks the streak but not the quest

Given "Take medication" has a streak of 6 and was last completed two days ago
When Bren opens the board today
Then "Take medication" is on the board and is not complete
And the streak is 0
And the quest is still visible and has not been removed

### CUS-09 Act for the infant

Given the son has the quest "Feed and change" for today
When Bren completes the quest for the son
Then the quest is complete on the character of the son
And the record states that Bren acted for the son
And the son gains the experience and the reputation of the quest
And Bren gains the same experience and reputation in the Apothecary track as care credit

### CUS-10 Every character uses the same screens

Given the daughter is selected and has the child life stage
When the board is shown
Then it is the same board that every other character sees
And no alternate or reduced interface exists in the application

### CUS-11 A weekly quest resets on its own day

Given "Buy groceries" has a weekly cadence with Saturday as its day
When the party clock moves from Friday to Saturday
Then "Buy groceries" is on the board for that week and is not complete
And it does not appear again until the following Saturday

### CUS-12 The skill line rises with repeated work

Given the Cooking skill line of Bren is at level 1 with 0 experience
When Bren completes "Cook the evening meal" enough times to pass the level 2 threshold
Then the Cooking skill line is at level 2
And the application reports the new skill level

### CUS-13 Author an achievement at run time

Given Bren wants a long term goal that is not a daily quest
When Bren creates an achievement named "Iron Chef" that triggers when the Cooking track reaches Revered
Then the achievement belongs to the party and is not yet awarded
And completing cooking quests until the Cooking track reaches Revered awards the achievement
And the award is recorded once and not again

### CUS-14 Unlock a harder recipe with earned tokens

Given Bren holds 6 Chef's Marks and the Cooking track is at Honored
And "Recipe: Slow Roast Lamb" costs 5 Chef's Marks and requires Honored
When Bren unlocks the recipe
Then Bren owns "Recipe: Slow Roast Lamb" permanently
And Bren holds 1 Chef's Mark
And the recipe cannot be unlocked a second time

### CUS-15 See what is due and what is late

Given today is a school day, the lunchboxes are not packed, and the bills were due yesterday
When Bren opens the reminder panel
Then the lunchbox quest is listed as due today
And the bill quest is listed as late
And each entry states which character it belongs to

### CUS-16 Work stays inside the household

Given a second Google account that belongs to another household
When that account signs in and requests the party of Bren
Then the request is refused
And no data of the party of Bren is returned

### CUS-17 Choose a class that the person enjoys

Given the daughter is being created and cannot yet read well
When Bren shows her the class gallery and she picks The Seer
Then her character holds the Seer class
And the class does not stop her from holding any quest
And a quest in a skill line that the Seer favours grants one extra reputation

### CUS-18 A character grows without losing progress

Given the daughter has the child life stage, is at level 4, and holds two titles
When Bren changes her life stage to adult
Then her level, her experience, her tokens, her unlocks, her titles and her history are unchanged
And she may now hold an account of her own

### CUS-19 See what the next week of work will buy

Given the Cooking track of Bren is at Friendly and he holds 2 Chef's Marks
When Bren opens the market on the Cooking tab
Then the tier 2 recipes show as needing 1 more Chef's Mark
And the tier 3 recipes show as needing the Honored standing
And no unlock is hidden from him

### CUS-20 A locked reward is the reason to cook tomorrow

Given Bren is 1 Chef's Mark short of "Recipe: Fresh Bread"
When Bren completes "Cook the evening meal" today
Then the application reports that "Recipe: Fresh Bread" can now be unlocked

### CUS-21 Tokens cannot be traded between tracks

Given Bren holds 20 Chef's Marks and 0 Steward's Marks
When Bren tries to unlock a Ledger reward that costs 3 Steward's Marks
Then the unlock is refused
And the message states that Steward's Marks are needed
And his Chef's Marks are unchanged

### CUS-22 The household adds its own recipe

Given the household has a family recipe that is not in the content files
When Bren adds an unlock named "Recipe: Nan's Christmas Pudding" to the Cooking track at the Revered standing for 8 Chef's Marks
Then the unlock appears in the market for the party
And no application code was changed to add it

## 5. Coverage

Every story above must have a test class in
`tests/Modron.Application.Tests` or, where the story is about the API surface or
a component, in `tests/Modron.Api.Tests` or `tests/Modron.Web.Tests`.

| Story | Suite | State |
| --- | --- | --- |
| CUS-01 | Application | planned |
| CUS-02 | Application | planned |
| CUS-03 | Application | planned |
| CUS-04 | Web | planned |
| CUS-05 | Application | planned |
| CUS-06 | Application | planned |
| CUS-07 | Application | planned |
| CUS-08 | Application | planned |
| CUS-09 | Application | planned |
| CUS-10 | Web | planned |
| CUS-11 | Application | planned |
| CUS-12 | Application | planned |
| CUS-13 | Application | planned |
| CUS-14 | Application | planned |
| CUS-15 | Application | planned |
| CUS-16 | Api | planned |
| CUS-17 | Application | planned |
| CUS-18 | Application | planned |
| CUS-19 | Web | planned |
| CUS-20 | Application | planned |
| CUS-21 | Application | planned |
| CUS-22 | Application | planned |

## 6. Later needs

These are recorded so that the design does not block them. They are not in the
first release.

1. Gmail integration, so that a waiting email becomes a quest.
2. Google Tasks integration, so that the two systems hold the same list.
3. The leader writes new achievements for wider life goals, for example study,
   exercise and money.
4. The daughter gets her own account when she is old enough.
5. Notification outside the application, when the user asks for it.
