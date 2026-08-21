# Modron Game Design

Modron turns household work into a role playing game. This document holds the
rules. The customer that the rules serve is described in
[CUSTOMER.md](CUSTOMER.md). The structure that holds the rules is described in
[ARCHITECTURE.md](ARCHITECTURE.md).

## 1. Design goals

1. Make the next action visible in one glance.
2. Give an immediate reward for every completed action.
3. Make progress permanent, so effort is never lost.
4. Let a missed day cost a streak, but never remove the work.
5. Reward care work for another person as real work.
6. Keep all content editable at run time by the party leader.

## 2. Entities

| Entity | Kind | Purpose |
| --- | --- | --- |
| Party | Household | The boundary of ownership. Holds a time zone and a reset hour |
| Character | Person | Holds class, life stage, level, experience, skills, reputation, tokens, unlocks and history |
| CharacterClass | Content | An archetype that names what a character contributes, and the skill lines it favours |
| SkillLine | Content | A named track of related work, for example Cooking |
| SkillProgress | State | The level and experience of one skill line on one character |
| QuestDefinition | Content | A template of work. Holds cadence, reward and skill line |
| QuestInstance | State | One dated occurrence of a definition for one character |
| CompletionRecord | History | Who completed what, for whom, and when |
| ReputationTrack | Content | A standing ladder that belongs to one skill line |
| ReputationProgress | State | The points and standing of one track on one character |
| TokenBalance | State | How many tokens of one skill line a character holds |
| UnlockDefinition | Content | A permanent reward, its kind, its cost in tokens and its required standing |
| OwnedUnlock | State | An unlock that a character has bought |
| ConsumableUse | History | Proof that a consumable was spent, for the household to honour |
| AchievementDefinition | Content | A goal with a trigger and a reward |
| AchievementAward | History | Proof that a character met an achievement |

Content entities are created by the party leader at run time. State and history
entities are created by the system.

## 3. Character

### 3.1 Class

A class is the identity that the person chooses. It is the fun part of the
character sheet. A class is drawn from the archetypes in section 3.2. It names
what the person contributes to the household, in the language of an adventuring
party.

A class does not restrict what a character may do. Any character may hold any
quest in any skill line. A class does three things:

1. It gives the character a name and a role that the person is proud of.
2. It suggests which skill lines suit the character, and the interface offers
   those first when the leader writes a quest.
3. It grants a small reputation bonus on quests in the skill lines that the class
   favours. The bonus is a nod, not a requirement. See section 3.4.

A class is chosen at creation and may be changed later. Changing a class never
removes experience.

### 3.2 Class archetypes

| Class | The role | Duties to the party | Favoured skill lines |
| --- | --- | --- | --- |
| The Sentinel | The unshakable wall | Holds the frontline and keeps watch. Makes sure that others can work without fear of ambush or hazard | Housekeeping, Wellbeing |
| The Paragon | The inspiring ideal | Leads by example, draws the pressure, and holds the values of the group steady | Housekeeping, Scholar |
| The Shepherd | The keeper of the flock | Guards the health and the spirit of the party through hard journeys. Nobody is left behind | Wellbeing, Cooking |
| The Catalyst | The force multiplier | Sets up advantage, makes openings, and raises what the others already do well | Provisioning, Ledger |
| The Warden | The sanctuary builder | Secures safe places to rest and recover, and holds the ground around them | Housekeeping, Provisioning |
| The Scholar | The seeker of truth | Reads what others cannot, finds the weakness, and turns knowledge into an advantage | Scholar, Ledger |
| The Artisan | The master creator | Keeps the gear working, builds what is missing, and gets past the physical barrier | Cooking, Housekeeping |
| The Seer | The reader of fate | Sees the unseen, spots the illusion, and senses the danger before it lands | Scholar, Wellbeing |
| The Pathfinder | The waymaker | Guides the group through wild country or crowded streets, forages, and opens the escape route | Provisioning, Cooking |
| The Phantom | The unseen hand | Does the high stakes work without drawing attention, and gathers what others cannot reach | Housekeeping, Ledger |
| The Herald | The envoy and orator | Commands the social encounter, brokers the alliance, and turns a hostile room | Ledger, Scholar |
| The Strategist | The mastermind | Plans the approach, the logistics and the fallback before the party moves | Ledger, Provisioning |

Notes on this table:

1. The classes are seed data, not code. The leader may add a class, rename one,
   or change which skill lines a class favours.
2. The list is deliberately broad. A household finds itself in it. Bren is a
   Shepherd or an Artisan. The daughter may want to be a Seer because it sounds
   the best, and that is a good reason.
3. No class is stronger than another. The favoured skill bonus is the same size
   for every class.

### 3.3 Life stage

A life stage is the mechanical part of the character. It sets what the character
can do in the application. It is separate from the class, so a six month old
child can be a Paragon.

| Life stage | Can hold an account | Can act for itself |
| --- | --- | --- |
| Adult | yes | yes |
| Elder | yes | yes |
| Child | yes, later | yes |
| Infant | no | no. Another character acts |

Every character uses the same screens. Anyone able to complete their own work
can read the detail of it, and a second interface would be one more thing to
build, test and keep honest for no gain.

The life stage never changes the reward rules. A quest completed for an infant
grants the same experience as the same quest completed by an adult. Care work is
real work.

A life stage may be changed by the leader as the person grows. The daughter
moves from Child to Adult in time, and keeps her class, her level and her
history.

### 3.4 Favoured skill bonus

A quest in a skill line that the class favours grants one extra reputation on
that track. It does not change the experience and it does not change the tokens.
The bonus is the same for every class. It gives the class choice a small effect
that is felt over a season without making any class better.

### 3.5 Character sheet

| Field | Type | Notes |
| --- | --- | --- |
| Name | text | Required |
| Class | class identifier | Required. From section 3.2 |
| LifeStage | Adult, Elder, Child or Infant | Required. From section 3.3 |
| Role | Leader or Member | One leader for each party |
| Level | whole number | Starts at 1 |
| Experience | whole number | Total earned, never reduced |
| Skills | SkillProgress for each skill line | Starts at level 1 with 0 experience |
| Reputation | ReputationProgress for each track | Starts at Neutral with 0 points |
| Tokens | TokenBalance for each skill line | Starts at 0 |
| Unlocks | list of OwnedUnlock | Recipes, cosmetics, components and enhancements owned |
| Consumables | count for each consumable unlock | Bought more than once, spent on real life |
| Titles | list of text | Earned from achievements |
| ClassLevels | class level for each class | Starts at 1 in the creation class. See section 3.6 |
| LinkedAccount | account identifier or empty | Empty until the person has an account |

Experience is never removed. A penalty affects a streak, never a total. This is
the rule that makes progress feel permanent.

### 3.6 Multiclassing

A character level is never only a number. Each time the character level rises,
the character earns one class point. A class point buys one level in any class
from section 3.2, including a class the character has never touched. The class
chosen at creation starts at class level 1 and stays the identity of the
character; multiclass levels sit beneath it.

A class level grants a proficiency on quests in the skill lines that the class
favours. The proficiency formula is the same for every class, so no class is
stronger than another and balance holds by construction:

1. Each class level adds one percent to the chance of finding loot (section
   6.8) on quests in the favoured skill lines, to a maximum of ten percent in
   total.
2. Every five class levels add one reputation to each quest in the favoured
   skill lines.

Example: five levels of Sentinel make the character five percent likelier to
find loot on Housekeeping and Wellbeing quests, and grant one extra
reputation on each of them. The duties spread themselves across the party:
whoever trains into a class becomes the person the household calls for that
work, and is paid a little better for it.

Class points are spent on the character sheet, and may be saved. Spending is
never undone, and no point is ever lost.

## 4. Skill lines

A skill line groups work of one kind. Completing a quest raises the skill line
that the quest names, and raises the character.

The first release ships these skill lines as seed data. They are records, not
code. The leader may rename them, add more, or remove one that is not used.

| Skill line | Covers | Real world intent |
| --- | --- | --- |
| Cooking | Preparing meals | The strongest motivator for this user |
| Provisioning | Shopping, stock, lunchboxes | The gathering counterpart of cooking |
| Housekeeping | Dishes, laundry, tidying | Repeated maintenance work |
| Scholar | Homework, reading, music practice | Learning, for the adult and the child |
| Ledger | Bills, email, paperwork | Work that is avoided most |
| Wellbeing | Health, hygiene, self-care, care of another person | The daily upkeep of a body, for the adult, the infant and the elder |

## 5. Progression

### 5.1 Skill level curve

The experience needed to move from level `n` to level `n + 1` is:

$$ \text{skillCost}(n) = 100 \times n $$

The total experience needed to reach level `n` from level 1 is:

$$ \text{skillTotal}(n) = 50 \times n \times (n - 1) $$

A worked example, with a quest that gives 50 experience:

| Skill level | Total experience | Quests at 50 experience |
| --- | --- | --- |
| 1 | 0 | 0 |
| 2 | 100 | 2 |
| 3 | 300 | 6 |
| 4 | 600 | 12 |
| 5 | 1000 | 20 |
| 10 | 4500 | 90 |

A daily quest at 50 experience reaches skill level 5 in about three weeks. This
is a deliberate pace. The first levels come quickly and hold attention. The
later levels take a season and give the long track that a profession gives in a
game.

### 5.2 Character level curve

Character experience is the sum of all experience earned, across all skill
lines. The cost of a character level is higher, so the character level moves
more slowly than any one skill.

$$ \text{levelCost}(n) = 250 \times n $$

$$ \text{levelTotal}(n) = 125 \times n \times (n - 1) $$

### 5.3 Rule for many levels at once

A single completion may cross more than one threshold. The rule applies
repeatedly until the remaining experience is below the next cost. The result
reports every level reached, so the screen can show each one.

## 6. Quests

### 6.1 Definition and instance

A QuestDefinition is a template that the leader writes once. A QuestInstance is
one dated occurrence of that template for one character. The board for a day is
built from the definitions that are active on that day.

An instance is created when the board is first requested for a date. An instance
is never created ahead of time for a date that has not arrived. This keeps the
store small and lets the leader change a definition without rewriting a future
that has not happened.

### 6.2 Quest definition fields

| Field | Type | Notes |
| --- | --- | --- |
| Name | text | Required. Shown on the board. The fantasy lives here |
| TaskGoal | text | Required. A literal, unambiguous statement of what must be done, in plain language: "check remaining nappies, formula, zinc cream". No flavour, no room for interpretation |
| AssignedTo | character identifier or empty | Empty makes it a pick-up quest for the whole party. See section 6.9 |
| SkillLine | skill line identifier | Required. Where the experience goes |
| Cadence | Daily, Weekly, Monthly or Once | Required. Once is the default |
| ActiveDays | set of week days | Used by Daily. Empty means every day |
| DueDay | week day or day of month | Used by Weekly and Monthly |
| ExperienceReward | whole number | Required, greater than zero |
| ReputationReward | whole number | Required, zero or more. Points on the track of the skill line |
| TokenReward | whole number | Required, zero or more. Usually one or two |
| BonusUntil | time of day or empty | Optional bonus window. See section 6.6 |
| CareCreditTo | skill line identifier or empty | Set when work is done for another character |
| IconKey | text | Used by the child screen |
| IsRetired | true or false | A retired definition creates no new instance. History is kept |

A definition is never deleted while history refers to it. Retiring it stops new
instances and keeps the past intact.

### 6.3 Cadence and reset

| Cadence | Period | Reset |
| --- | --- | --- |
| Daily | One calendar day in the party time zone | At the party reset hour |
| Weekly | The seven days that contain the due day | At the reset hour on the due day |
| Monthly | The calendar month | At the reset hour on the due day of the month |
| Once | No period | Never. Complete once and it retires itself |

Once is the default cadence, because most real work is occasional: the taxes,
the birthday present, the oven. A retired Once quest is never deleted; any
member may reactivate it, and it returns to its board as if new. The taxes
come back every year, and so does their quest.

The reset hour is a party setting. The default is 04:00. A late night belongs to
the day before, which suits an adult who works after the children sleep.

Every calculation uses the party time zone. No calculation uses the server zone
or the browser zone.

### 6.4 Streaks

A streak counts consecutive periods in which the quest was completed.

1. Complete in the current period: the streak rises by one.
2. Miss one whole period: the streak returns to zero at the next board request.
3. The quest is never hidden and never removed by a miss.
4. A streak is stored on the quest state, not on the character.

A streak bonus adds tokens, and does not add experience and does not add
reputation. This keeps the two progress curves clean and keeps the bonus a treat
rather than a requirement.

$$ \text{bonus} = \min(\lfloor \text{streak} / 5 \rfloor, 5) $$

The bonus is added to the token reward. It stops rising at five, so a long streak
is a matter of pride and not a source of unbounded tokens.

### 6.5 Completion

A completion needs an actor and a subject. The actor is the character of the
signed in person. The subject is the character that holds the quest.

1. The quest instance is marked complete for its period.
2. The subject gains the experience of the quest, in the named skill line, and
   the same amount as character experience.
3. The subject gains reputation on the track of that skill line, plus one extra
   when the skill line is favoured by the class of the subject.
4. The subject gains the tokens of the quest, in the token of that skill line,
   plus the streak bonus in tokens.
5. If the actor is not the subject, and the definition names a care credit skill
   line, the actor gains the same experience and the same reputation in that
   skill line. This is how the leader is rewarded for the care of the infant and
   the elder.
6. A CompletionRecord is written with the actor, the subject, the instant and
   every reward that was granted.
7. Achievement triggers are evaluated.
8. Any unlock that has just become affordable is reported, so that the screen can
   say what the work has earned the right to buy.

Step 8 matters more than it looks. The moment that motivates is not the token
arriving, it is being told that the tokens now buy something.

A quest that is already complete for its period cannot be completed again. The
attempt fails and reports the reason. It does not silently do nothing.

### 6.6 Bonus windows

A quest may name a time of day, for example "As Prescribed, before 21:00"
or "Pack the schoolbag, before 19:30". The time is a bonus window, never a
deadline: completing the quest while the window is open grants one extra
token, the Prepared bonus. A quest completed after the window grants the full
normal reward. Nothing is ever lost, docked or marked late.

This framing is deliberate. The person this application serves does not need
another source of shame; he needs a reason to do the thing now rather than at
midnight. The interface shows the window as an opportunity — "bonus expires in
3h" — on the roster, the board and the reminder panel, and simply stops
showing it once it has passed. Packing the schoolbag the night before and
walking out the door on time are exactly the habits these windows exist to
build.

### 6.7 Guild boosts

Each guild sells a boost consumable at its market stall, in the shape of a
banner. Using one raises that guild's quests for the next 24 hours:

1. Each quest of that guild grants one extra token.
2. Each quest of that guild grants 25 percent more experience, rounded up.

The point of a boost is the combo: raise the banner of The Household, then
blitz every cleaning quest while it flies. Work that clusters is work that
happens. A boost never affects another guild, and two boosts of the same guild
do not stack; using the second extends the time.

### 6.8 Quest loot

Every completion rolls once for bonus loot. Loot is a trophy: a named,
flavoured item with a rarity, held in the inventory. Loot never grants
experience, reputation or tokens, and never changes a rule. It exists because
opening a surprise is fun, and because a rising chance is one more reason to
keep a streak.

The chance to find loot rises with the streak of the completed quest:

$$ \text{chance} = \min(5 + 3 \times \text{streak}, 40)\% $$

When the roll succeeds, a rarity is drawn: Common 60%, Rare 30%, Epic 9%,
Unique 1%. A unique item is found once per character; a second draw becomes
epic. Items are drawn from the loot table of the quest's guild, backed by a
shared table. The table lives in `content/loot.yaml` and follows the humour of
the game this design borrows from: the reward for cooking every night deserves
to be Mystery Meat.

### 6.9 Pick-up quests

A quest with no assigned character is a pick-up quest. It sits on a shared
board that every character sees, and any character who can act may complete
it. The reward goes to whoever does the work.

Pick-up quests carry the occasional work that belongs to nobody: the taxes,
the birthday present, the oven. They are usually Once quests with large
rewards, and reactivating one (section 6.3) puts it back on the shared board
for the next taker.

Taking one on after finishing your own work is the mark of a true guildmate,
and pays accordingly: when every quest on the actor's own board for the day is
already complete, a pick-up quest grants the Above and Beyond bonus — half
again the experience, rounded up, and one extra token.

### 6.10 Delegation

Any member may delegate an assigned quest to another character who can act,
instead of completing it. The quest moves to that character's board and the
reward goes to whoever does the work.

Delegation sits next to completion in the interface, deliberately. The failure
mode of this household is one person quietly going under while holding every
duty; handing a task over must be one tap, visible, and free of guilt. Shared
work is the point of a party.

## 7. Achievements

An achievement is a goal that the leader writes at run time. It has a trigger
that the system evaluates after each completion.

### 7.1 Trigger kinds

| Trigger | Parameters | Met when |
| --- | --- | --- |
| SkillLevelReached | skill line, level | The skill line of the character reaches the level |
| CharacterLevelReached | level | The character level reaches the level |
| QuestCompletedCount | quest definition, count | The quest was completed that many times in total |
| StreakReached | quest definition, length | The streak of the quest reaches the length |
| StandingReached | skill line, standing | The reputation track reaches the standing |
| UnlocksOwnedCount | skill line, count | That many unlocks are owned on one track |
| SkillLineStreakReached | skill line, length | Any one quest of the skill line reaches the streak |
| SkillLineCompletedCount | skill line, count | That many completions in the skill line in total |
| DelegatedCount | recipient, count | The character handed that many quests to another member |

These nine kinds cover the goals in CUSTOMER.md. A new kind is a new record in
the domain and one new case in the evaluator. No other layer changes.

Delegation is counted on the character who gives the work away, not the one who
receives it, because asking for help is the behaviour worth rewarding. The
recipient may be narrowed to a life stage: handing work to a child teaches
independence, handing it to an elder is teamwork, and handing it to anybody at
all shares the burden. A single delegation counts once for its recipient's life
stage and once for "anyone", so the broad ladder always moves.

Any member may author an achievement, for themselves or for another character.
The first release also ships `content/achievements.yaml`, a catalogue of more
than one hundred achievements built around habit formation: show up for three
days, then a week, then a month; come back after a break; do the avoided thing
first. The catalogue is seed data like every other content file.

### 7.2 Rules

1. An achievement is awarded once for each character. A second trigger does
   nothing.
2. An achievement may grant a title and tokens, and grants no experience and no
   reputation. A goal is a mark of honour, not a shortcut through the levels.
3. An achievement holds a title that the character may display.

Example, from CUS-13: name "Iron Chef", trigger StandingReached with the Cooking
track at Revered, reward the title "Iron Chef" and eight Chef's Marks.

## 8. Reputation, tokens and unlocks

This is the reward economy. It replaces a single pool of gold. The design copies
the loop that World of Warcraft uses for profession dailies, because that loop is
the one that held this user for years.

### 8.1 The loop that we are copying

A cooking daily in World of Warcraft grants three things at once:

1. Skill points, which raise the profession.
2. Reputation with a faction, which raises a standing.
3. A token, the Epicurean's Award, which is saved and spent.

The standing gates what the vendor will sell. The tokens pay for it. A recipe
costs three tokens, so a recipe is three days of work. The Chef's Hat costs one
hundred tokens, which is a season of work and a thing to aim at for months.

The important property is that the reward is a permanent unlock, not a number
that goes up. Learning a recipe changes what the player can do forever. That is
far stronger than a coin balance, and it is the property that this application
needs.

Reference: the reputation tiers and the Epicurean's Award costs are taken from
the World of Warcraft wiki pages for Reputation and for Daily cooking quests.

### 8.2 Guilds and reputation

Every skill line is represented by a guild. The guild is the face of the
reputation track: quests of a skill line earn standing with its guild, and the
guild's stall in the market sells the rewards of that track. Reputation is
never lost.

| Skill line | Guild |
| --- | --- |
| Cooking | The Kitchen |
| Provisioning | The Larder |
| Housekeeping | The Household |
| Scholar | The Study |
| Ledger | The Counting House |
| Wellbeing | The Sanctum |

The tiers use the World of Warcraft names, starting at Neutral. The lower hostile
tiers are not used, because nothing in a household should begin as hostile.

| Standing | Reputation to enter | Meaning in the household |
| --- | --- | --- |
| Neutral | 0 | The work is new |
| Friendly | 300 | The work is becoming a habit |
| Honored | 900 | The work is reliable |
| Revered | 2100 | The work is a strength |
| Exalted | 4500 | The work is mastered |

The real game uses 3000 to 21000 points across these tiers, tuned for months of
play by an adult with hours each day. The numbers above are the same shape,
scaled so that a household reaches Exalted on one track in about a season.

With a daily quest granting 25 reputation:

| Standing | Days of that daily |
| --- | --- |
| Friendly | 12 |
| Honored | 36 |
| Revered | 84 |
| Exalted | 180 |

A standing gives no bonus by itself. It gates unlocks, and it is a visible mark
of progress. This is deliberate: a standing that granted a bonus would push the
person to grind a track rather than live a balanced life.

### 8.3 Tokens

A token is a earned mark that belongs to one skill line. It is not general
purpose. Cooking work earns Chef's Marks; it does not earn anything that buys a
Housekeeping unlock. This keeps each track honest, and it means that work in one
area cannot be traded away to avoid work in another.

| Skill line | Token | Named after |
| --- | --- | --- |
| Cooking | Chef's Mark | The Epicurean's Award |
| Provisioning | Forager's Mark | Gathering and supply work |
| Housekeeping | Warden's Mark | Keeping the sanctuary |
| Scholar | Scholar's Mark | Study and practice |
| Ledger | Steward's Mark | Accounts and correspondence |
| Wellbeing | Keeper's Mark | Keeping a household well |

A daily quest grants one or two tokens. The variation is taken from the real
game, where one daily gives one award and another gives two. Variation makes the
board interesting to read.

### 8.4 Unlocks

An unlock is the actual reward. It is a permanent, named thing that the character
gains. An unlock has a cost in tokens of one skill line, and a required standing
on that track.

There are five kinds of unlock. Each kind suits different classes and different
people, so that every track has rewards that its owner actually wants.

| Kind | What it is | Example |
| --- | --- | --- |
| Recipe | A real thing the person can now make or do, in increasing difficulty | Recipe: Slow Roast Lamb |
| Cosmetic | An appearance change on the character or the party page | The Chef's Hat, a character portrait border |
| Consumable | A single use item that the person spends on real life | A Night Off, a Takeaway Voucher |
| Component | A crafting material that a higher unlock requires | A Sharpened Knife, Rare Spices |
| Enhancement | A permanent, small, honest improvement to a character stat | Steady Hands, Iron Stomach |

Rules:

1. An unlock needs both the standing and the tokens. Missing either one fails
   and reports which one is missing.
2. A recipe, cosmetic, component or enhancement is bought once. A second attempt
   fails.
3. A consumable may be bought more than once, and is held in the inventory with
   a count. Spending one writes a record so that the household honours it.
4. An unlock may require another unlock first. This is how a recipe chain is
   built: a simple dish is the prerequisite of a harder one.
5. No unlock grants experience or reputation. An unlock is the end of the chain,
   not a shortcut through it.

### 8.5 Recipe chains

The recipe chain is the most important unlock kind, because it is the one that
teaches a real skill. A chain moves from a thing anybody can do to a thing worth
being proud of.

The Cooking chain, as an example of the shape:

| Tier | Standing | Cost | Recipe |
| --- | --- | --- | --- |
| 1 | Neutral | 3 | Scrambled Eggs |
| 1 | Neutral | 3 | Simple Tomato Pasta |
| 2 | Friendly | 3 | Roast Chicken and Vegetables |
| 2 | Friendly | 3 | Fresh Bread |
| 3 | Honored | 5 | Slow Roast Lamb |
| 3 | Honored | 5 | Risotto from Scratch |
| 4 | Revered | 8 | Fresh Pasta by Hand |
| 4 | Revered | 8 | Whole Fish, Filleted and Pan Fried |
| 5 | Exalted | 12 | A Three Course Meal for Guests |

The tiers are named for the household, not for the game: a tier 1 recipe is a
weeknight, a tier 5 recipe is a birthday. The person is learning to cook, and the
application is keeping score in a way that feels like a profession rising.

### 8.6 Enhancements

An enhancement is the one unlock kind that touches the character sheet. It is
kept deliberately small and honest.

| Enhancement | Track | Effect |
| --- | --- | --- |
| Steady Hands | Cooking | The Cooking track grants one extra reputation for each quest |
| Iron Stomach | Cooking | Unlocks the tier 5 recipe slot |
| Deep Pantry | Provisioning | Provisioning quests grant one extra token every fifth completion |
| Light Sleeper | Wellbeing | The reminder panel shows Wellbeing quests first |
| Clear Desk | Ledger | A missed Ledger period reduces the streak by half rather than to zero |
| Quick Study | Scholar | The Scholar track grants one extra reputation for each quest |

An enhancement never grants experience and never grants tokens directly. The
strongest enhancement in the list is worth a few percent. This is a nod to
character building, not a power curve.

### 8.7 What each class wants

Every class can buy from every track. The table records what the class is likely
to want first, and the interface uses it to order the shop.

| Class | Wants first | Because |
| --- | --- | --- |
| The Sentinel | Enhancements, Components | Values reliability and readiness |
| The Paragon | Cosmetics, Titles | Leads visibly, wants the mark to show |
| The Shepherd | Recipes, Consumables | Feeds and cares for the party |
| The Catalyst | Components, Consumables | Sets up the next thing |
| The Warden | Cosmetics, Enhancements | Builds the home and makes it good |
| The Scholar | Recipes, Enhancements | Collects knowledge for its own sake |
| The Artisan | Recipes, Components | Makes the thing with the best tools |
| The Seer | Enhancements, Cosmetics | Wants foresight and a distinctive look |
| The Pathfinder | Components, Recipes | Gathers, then uses what was gathered |
| The Phantom | Consumables, Cosmetics | Quiet work, quiet rewards |
| The Herald | Cosmetics, Titles | The public face of the household |
| The Strategist | Enhancements, Components | Optimises the system itself |

### 8.8 Content is loaded from YAML

None of the tables in this section are written in code. They live in YAML files
under `content/`, and are loaded at start up and seeded into a new party.

```
content/
    skill-lines.yaml
    classes.yaml
    reputation-tracks.yaml
    achievements.yaml
    loot.yaml
    quest-templates.yaml
    unlocks/
        cooking.yaml
        provisioning.yaml
        housekeeping.yaml
        scholar.yaml
        ledger.yaml
        wellbeing.yaml
    quests/
        seed-quests.yaml
```

Rules for the content files:

1. A file is data. Adding a recipe is an edit to YAML, not a change to code.
2. Loading is strict. An unknown field, a missing required field or a reference
   to an identifier that does not exist fails the load with a message that names
   the file and the identifier. A silent skip is not acceptable, because a
   silently dropped reward is a broken promise to the user.
3. A party takes a copy of the content at creation. Later edits to the files do
   not rewrite the history of a party.
4. The leader may add content at run time. Run time content and file content use
   the same records.

## 9. Screens

The visual language across every screen is the one the source game taught this
user to read: dark stone panels in gold frames, a serif display face for
headings, red action buttons, purple experience bars, blue reputation bars and
the item-quality colours of section 6.8. It is implemented in plain CSS with no
component framework, so the markup owes nothing to the theme.

Every reward is announced by a burst that gathers for a beat before it breaks,
so the moment builds rather than merely fires. The colour names the event
before a word of it is read, and follows the bars the person already knows:

| Event | Colour |
| --- | --- |
| A quest completed | Blue |
| Something bought at a stall | Green |
| A standing gained | Teal |
| An achievement or a rare find | Gold |
| A level gained, character or skill | Purple, as the experience bars are |

The burst is decoration only. Every number it celebrates is also written in the
reward panel beneath it, so a person who turns motion off in their system
settings loses nothing but the movement.

### 9.1 Party roster, the landing screen

The first screen shows every character in the party as a card. Each card shows
the name, the class, the level, the experience bar and the count of quests
that are still open today.

Each card also carries a quest tracker, in the style of the objective tracker
of the source game: the character's open quests for today, each with its icon
and name, ordered by urgency. A quest whose bonus window has passed sorts
first and shows its time in red; a window closing soon shows in orange; an
open window shows its countdown in gold; work with no window sits below. The
tracker exists because a task that is not visible does not exist — the whole
day must be readable in one glance from this one screen, without opening
anything.

Below the character cards, the shared pick-up quests appear last, as the
optional extras they are.

Nothing else happens until a character is selected. This is the rule from CUS-04.
It gives the person one decision at a time.

### 9.2 Character creation

The person picks a name, then a class from a gallery of archetype cards, then a
life stage. The class gallery is the interesting screen: each card shows the
role, the duties and the favoured skill lines. This is the moment that makes the
application feel like a game rather than a list.

The system sets level 1, zero experience, a skill progress record at level 1 for
each skill line of the party, every reputation track at Neutral, and zero tokens.

### 9.3 Quest board

The board of the selected character for today. Each row shows the name, the
first step, the skill line, the reward and the streak. A completed quest stays
visible and shows as complete, so that the day shows what was done.

Below the character's own quests sit two more sections:

1. The pick-up board (section 6.9), shared by the whole party, with the Above
   and Beyond bonus called out when the character's own board is clear.
2. The once-off ledger: retired Once quests, each with a reactivate action.

On completion the screen shows the experience gained, the reputation gained, the
tokens gained, the skill bar moving, the standing bar moving, and any level or
standing reached. If the new tokens have made an unlock affordable, the screen
says so and offers the shop.

The completion is celebrated, not merely reported. Section 1.1.3 of
[CUSTOMER.md](CUSTOMER.md) is the reason: a finished task gives this person no
feeling of reward on its own, so the application must supply it. A completion
fires a burst of light and sparks, the rewards land one after another so the eye
reads each gain, and the row flashes gold. A level, a standing, an achievement
or rare loot raises a banner across the screen and throws a larger burst.

Two rules hold the fanfare honest:

1. It never blocks input. The celebration is drawn over the page and cannot be
   clicked; the next quest can be completed while it plays.
2. It obeys the reduced motion setting of the operating system. The information
   stays, the movement stops.

### 9.4 Reminder panel

Two lists for the whole party. Due today, and late. Each entry names the
character it belongs to, and an entry with a deadline (section 6.6) shows its
countdown. This is the rule from CUS-15.

### 9.5 The Market

The reward shop. One stall for each guild, shown as one tab for each skill
line. The screen states the loop in plain sight: work earns guild standing and
guild tokens, standing opens a stall's tiers, and tokens pay for the goods.

Each stall shows, top to bottom:

1. The guild name, the current standing, and the standing bar with the points
   still needed for the next standing.
2. The tokens of that guild that the character holds.
3. The unlocks of that guild, grouped into standing tiers.

Every unlock shows in one of four states, and none is ever hidden:

1. Owned.
2. Affordable now.
3. Standing is enough but tokens are short, with the number still needed.
4. Standing is not yet high enough, with the standing required.

Showing a locked reward is the point. The person needs to see what the next week
of work buys. A hidden reward motivates nobody.

### 9.6 Author screens

Forms for quest definitions and achievements are open to every member: any
member may write a quest or an achievement, for themselves or for another
character. The unlock form is reachable by the leader only.

Writing a quest is a guided path, in this order:

1. Start from a template: one of the common tasks in
   `content/quest-templates.yaml`, a copy of an existing quest, or blank.
2. Name the quest and state the task goal in plain, literal language.
3. Choose the guild, the cadence and an optional bonus window.
4. Choose a reward tier. Custom numbers stay available, but two tiers cover
   almost everything:

| Tier | Experience | Reputation | Tokens | Meant for |
| --- | --- | --- | --- | --- |
| Standard | 50 | 25 | 1 | Everyday work |
| Elite | 120 | 80 | 3 | Heavy, avoided or rare work |
| Custom | any | any | any | When the tiers do not fit |

5. Assign it, last. The assignee is the final decision because the work should
   be defined before it is given — and "Anyone" is always on the list.

### 9.7 Quest management

The leader's console for the household setup. It lists every quest definition
with its assignee, cadence, rewards and state, and offers:

1. An active toggle. Switching a quest off retires it: it creates no new
   instance and keeps its history, per section 6.2. Switching it back on
   returns it to its board.
2. Edit rewards, by tier or by number.
3. Add from the template library: fifty common household tasks shipped in
   `content/quest-templates.yaml`, each with a literal task goal, a suggested
   guild, cadence and tier. Adding one opens the guided path with everything
   prefilled, so the leader only confirms and assigns.

### 9.8 Character sheet

One page for each character. It shows the identity and every earned number in
one place:

1. Name, class, role and life stage.
2. Character level, total experience and the bar to the next level.
3. Class levels, with unspent class points and the training controls of
   section 3.6.
4. Every skill line with its level and its bar.
5. Every guild with its standing and its bar.
6. Every token balance.
7. Titles earned from achievements.

Display settings live on this page. A setting changes how the screen looks for
that character and never changes a reward rule:

| Setting | Values | Default |
| --- | --- | --- |
| Theme | light, dark | Light |

### 9.9 Inventory

One page for each character, showing everything the character owns, grouped by
kind:

1. Recipes, the things the person has learned to make.
2. Cosmetics, shown on the character sheet and the party page.
3. Components, with the higher unlocks they feed named.
4. Enhancements, with their effect stated.
5. Consumables, with a count and a Use button. Using one writes a
   ConsumableUse record so the household can honour it, and a guild banner
   starts its 24 hour boost (section 6.7) at that moment.
6. Trophies found as quest loot (section 6.8), with their rarity and flavour
   text. A trophy does nothing, proudly.

## 10. Rules that the tests must prove

Each rule below becomes a test in `tests/Modron.Domain.Tests`.

| Rule | Statement |
| --- | --- |
| GD-01 | A new character is level 1, with 0 experience, every skill at level 1, every track at Neutral and every token at 0 |
| GD-02 | Experience awarded to a skill also raises character experience by the same amount |
| GD-03 | A skill reaches level 2 at 100 experience and level 5 at 1000 experience |
| GD-04 | One award may cross several thresholds and reports every level reached |
| GD-05 | Experience and reputation never fall |
| GD-06 | Completing in the current period raises the streak by one |
| GD-07 | Missing one whole period returns the streak to zero, and keeps the quest |
| GD-08 | The streak bonus is the streak divided by five, and never above five |
| GD-09 | A daily quest reappears after the party reset hour, in the party time zone |
| GD-10 | A weekly quest reappears only on its due day |
| GD-11 | A quest that is already complete for its period cannot be completed again |
| GD-12 | Care credit grants the actor experience and reputation only when the actor is not the subject |
| GD-13 | An achievement is awarded once, and a repeated trigger does nothing |
| GD-14 | An unlock without enough tokens fails, changes nothing, and reports the shortfall |
| GD-15 | A character with the infant life stage cannot be the actor of a completion |
| GD-16 | A class never restricts which quest a character may hold |
| GD-17 | A quest in a favoured skill line of the class grants one extra reputation |
| GD-18 | Changing the class or the life stage of a character keeps the level, the experience and the history |
| GD-19 | A reputation track enters Friendly at 300 and Exalted at 4500 |
| GD-20 | A track never falls below a standing it has reached |
| GD-21 | An unlock below the required standing fails, even when the tokens are enough |
| GD-22 | Tokens of one skill line cannot pay for an unlock of another skill line |
| GD-23 | An unlock with an unmet prerequisite fails and names the missing unlock |
| GD-24 | A recipe, cosmetic, component or enhancement cannot be bought twice |
| GD-25 | A consumable may be bought more than once and held with a count |
| GD-26 | No unlock grants experience or reputation |
| GD-27 | A content file with an unknown identifier fails the load and names the file |
| GD-28 | Loot grants no experience, no reputation and no tokens; it is a trophy only |
| GD-29 | A guild boost affects only its own guild and expires after 24 hours |
| GD-30 | A bonus window adds a token inside the window and changes nothing outside it |
| GD-31 | A display setting never changes a reward rule |
| GD-32 | A completed Once quest retires, keeps its history, and returns when reactivated |
| GD-33 | A pick-up quest rewards whoever completes it, with the Above and Beyond bonus only when the actor's own board is clear |
| GD-34 | Class points equal character level minus total class levels, and spending one is permanent |
| GD-35 | Class proficiency is the same formula for every class, capped at ten percent loot chance |
| GD-38 | A delegation counts for the character who gave the work away, once for the recipient's life stage and once for anyone |
| GD-36 | An archived definition creates no new instance and keeps its history |
| GD-37 | Delegating a quest moves it to the chosen character's board and changes no reward |

## 11. Not in the first release

1. Quest chains, where one quest opens the next.
2. Trading between characters.
3. Comparison with other households.
4. Difficulty that adjusts itself.

Random loot and timed boosts joined the design in sections 6.7 and 6.8 once the
core loop was proven: loot stays a trophy with no mechanical power, and a boost
is time-boxed and guild-scoped, so neither can distort the levelling curves.

Each of these is a reasonable later addition. None is needed to prove that the
loop works, and each one adds a way for the design to go wrong before the loop
is proven.

## 12. Engagement techniques and their sources

The mechanics in sections 6.6 to 6.8 are borrowed from techniques that games
and habit applications use deliberately:

| Technique | Used by | Where it lives here |
| --- | --- | --- |
| Visible countdown to a bonus | Rested experience timers, daily reset clocks | Section 6.6, bonus windows |
| Time-boxed bonus windows | Rested experience, weekend events | Sections 6.6 and 6.7, Prepared bonus and guild boosts |
| Variable ratio rewards | Loot drops, card packs | Section 6.8, quest loot |
| Streak escalation | Login streaks, habit chains | Sections 6.4 and 6.8, streak bonus and rising loot chance |
| Loss aversion framed gently | Streak counters that reset | Section 6.4, a miss costs the streak, never the work |
| Fresh start effect | Season resets | Section 7, achievements that reward returning after a break |
| Optional heroics | Bonus objectives, world quests | Section 6.9, pick-up quests and Above and Beyond |
| Build variety | Talent trees, multiclassing | Section 3.6, class points and proficiencies |

The line this design does not cross: no mechanic may punish, hide work, spend
real money or manufacture anxiety. Every technique above pulls; none pushes.
