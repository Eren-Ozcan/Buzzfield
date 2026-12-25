# Store listing and console setup

Working notes for the Play Console app (`com.yilkgames.buzzfield`), AdMob and Firebase.
Graphics (icon, feature graphic, screenshots) are never committed: they live in the gitignored
`docs/store-assets-originals/` and the private pictures repo (`pictures/buzzfield/`).
Studio-wide accounts and the new-game checklist: `C:\Projects\pictures\STUDIO.md`.
Ad placement rules: `C:\Projects\pictures\ADS_POLICY.md`.

## Status

| Step | State |
| --- | --- |
| Upload key (`android-keystore/`, backup in studio-private) | done 2026-09-29, SHA-1 `D8:AA:D7:2C:56:5C:8C:56:7D:AE:45:92:99:D4:F0:BC:FA:19:74:07` |
| Release AAB (`Buzzfield > Android > Build Release AAB`) | built 2026-11-24: `Buzzfield-0.1.0-1.aab` (version 0.1.0, code 1, 50.9 MB), signed with the upload key (SHA-1 `D8:AA:...:07`); built 2026-12-01: `Buzzfield-0.1.0-2.aab` (code 2, 82.2 MB with native symbols inside, 51.9 MB download); built 2026-12-23: `Buzzfield-0.1.1-3.aab` (version 0.1.1, code 3, 82.1 MB, target API 36), sent to the closed test (Alpha) the same day; built 2026-12-25: `Buzzfield-0.1.2-4.aab` (version 0.1.2, code 4, 82.1 MB), sent to the closed test the same day at 03:52 |
| AdMob app, rewarded + interstitial units, 2/hour cap on the interstitial | done 2026-09-29 |
| AdMob GDPR message "Buzzfield - AB tuzugu mesaji" (en; consent, manage options and do not consent buttons, all countries; app privacy URL `https://yilkgames.com/privacy-policy/`) | published 2026-11-24 |
| Firebase project `buzzfield-bloom-idle`, Android app, upload + debug SHA-1 | done 2026-09-29 |
| `Assets/google-services.json` (download from Firebase, backup in pictures) | done 2026-11-23 (`firebase apps:sdkconfig`) |
| Google Analytics linked to the Firebase project (property 556653411, account 409352671) | done 2026-09-29 |
| GA4 retention 14 months (event and user data); BigQuery daily export (sandbox, no streaming, no ad IDs); project in the `GAMES` list of the analytics archive script | checked 2026-11-23 |
| AdMob app linked to Firebase (ad revenue in Analytics) | done 2026-11-23 |
| Firebase Android API key restricted to package + SHA-1 (upload, debug); unused Browser key deleted | done 2026-09-29; Play app signing SHA-1 `66:40:DB:B8:E3:3E:8A:DF:26:CA:2F:DD:78:94:EE:D9:FD:B1:91:DD` (2026-11-24) added to the Firebase app and the key restriction 2026-12-01 |
| Play Console app created (app id `4973633463429436317`, game, free, en-US) | done 2026-11-23 |
| Internal test release uploaded (registers the package for developer verification) | rolled out 2026-11-24 17:56: 1 (0.1.0), notes en-US, tester list "Kapalı test testers" (19); temporary name "com.yilkgames.buzzfield (unreviewed)" until the app is reviewed. 2 (0.1.0) rolled out 2026-12-01 03:16 (store prices, native symbols); only warning: no R8 mapping file (minification is off). Play sends testers no email: installed copies update like any app, others need the opt-in link |
| Native debug symbols with the release AAB (Play warned on 1 (0.1.0): without them native crashes are unreadable in Crashlytics and Play Vitals) | `BuildReleaseAab` writes symbol tables into the AAB and a `symbols.zip` next to it (2026-12-01); first build with them is code 2, where Play picked them up from the bundle (no separate zip upload needed). Version 1 stays without symbols |
| In-app products created in Play Console (8 one-time products, purchase option `buy`, backward compatible, USD base price, other countries converted by Play, 174 countries, active) | done 2026-12-01 |
| Store listing text | ready (below) |
| Store graphics | default store listing created 2026-12-01 (texts below, icon, feature graphic, 4 phone screenshots; icon and feature graphic labelled AI-generated in Play) and sent for review with the closed test: icon and feature graphic from Google Flow (`docs/store-assets-originals/flow/2026-12-01/`: `icon_512.png`, `feature_1024x500_title.png`), 4 screenshots captured in game (`renders/2026-12-01/store_1..4.png`) |
| App content done 2026-11-23: ads (yes), sign-in (none needed), advertising ID (yes: analytics, advertising, fraud prevention), government / finance / health (none), trader (yes, Terms `https://yilkgames.com/privacy-policy/#terms`) | saved, goes to review with the first release |
| Content rating (IARC, contact yilkgamesstudio@gmail.com): no violence, fear, sex, gambling, language, drugs, crude humour; digital purchases yes, no random paid items, no trading, no chat, no location sharing. Result: Google Play 3+, PEGI 3, ESRB Everyone, USK 0, ClassInd 14+ | done 2026-11-23 |
| Privacy policy URL `https://yilkgames.com/privacy-policy/` | saved 2026-11-23 |
| Data safety (table below) | saved 2026-11-24, goes to review with the first release |
| Buzzfield in the yilkgames.com privacy policy and account deletion page (ads, Firebase Analytics + Crashlytics, Play Billing, Delete my data), then deploy | done 2026-11-23, live; analytics now waits for the consent answer (`FirebaseServices`) as the policy says |
| Target audience: 13+ (13-15, 16-17, 18+); under 13 would bring the Families policy (age gate, child-directed ads), which the game does not have | decided 2026-11-23, entered 2026-11-24; narrowed to 16+ (16-17, 18+) and saved 2026-12-23, reviewed with 0.1.1 (no change left in Publishing overview the same day) |
| Store settings: category Game > Simulation; contact email yilkgamesstudio@gmail.com, website `https://yilkgames.com` | saved 2026-12-01 (category goes to review with the next submission) |
| Closed test with 12+ testers for 14+ days | track "Alpha" sent for review 2026-12-01 and live the same day at 16:23: version code 2 (0.1.0), all countries, list "Kapalı test testers" (19), feedback yilkgamesstudio@gmail.com. 3 (0.1.1) sent for review 2026-12-23 and live the same day at 04:39; the invite with the join link went to the 19 testers at 06:54. Checked 2026-12-23: 0 testers opted in before the invite, so the 14 days with 12+ testers have not started; testers join through `https://play.google.com/apps/testing/com.yilkgames.buzzfield` |
| yilkgames.com game card | waiting for card art |

## Main store listing (en-US, default language)

The game is English only, so the listing is English only.

**App name** (30 max, 21 used)

    Buzzfield: Bloom Idle

**Short description** (80 max)

    Raise a buzzing swarm, make honey and bring every garden into full bloom.

**Full description** (4000 max)

    A quiet meadow, one little bee and a hive that is waiting to fill up with honey.

    Buzzfield is a relaxed idle game about bees and flowers. Your bees fly out to the
    flowers, bring nectar home and turn it into honey. Spend the honey on more bees and
    faster wings, and watch the garden come alive around your hive.

    GROW YOUR SWARM
    • Add bees one by one until the sky over the meadow is full of them
    • Merge three bees into a stronger one: Workers become Foragers, Foragers become Golden bees
    • Make them fly faster and make every drop of honey worth more

    BRING THE GARDEN INTO BLOOM
    • Every flower opens as your bees collect its nectar
    • Daisies, lavender and orchids, each worth more than the last
    • Fill the whole garden with flowers to complete it

    MOVE THE QUEEN
    • When a garden is in bloom, move your Queen to a new, richer one
    • Earn Royal Jelly for every move and spend it on lasting Queen abilities
    • Start every garden stronger than the one before

    PLAYS WHILE YOU ARE AWAY
    • Your bees keep working after you close the game
    • Come back to a pot of honey, or double it

    NO RUSH
    • Swipe across the flowers to shake out extra pollen when you feel like it
    • One-handed, portrait play that fits a few spare minutes

**Category**: Game › Simulation (idle). **Tags**: Idle, Casual, Simulation.

**Contact**: `yilkgamesstudio@gmail.com`, website `https://yilkgames.com/`.

**Privacy policy**: `https://yilkgames.com/privacy-policy/` (studio-wide page; add Buzzfield's
data to it before pointing Play at it, see STUDIO.md "Gizlilik ve veri silme").

## Graphics to make

The icon and the feature graphic are made in Google Flow, after the in-game bees and hive were
modelled on the same concepts, so they show what the game shows (decided 2026-12-01). Anything
that stands for gameplay comes from the real game: screenshots are captured and the promo video
is recorded in Unity, never generated (Play requires real gameplay). The prompts are private:
`pictures/buzzfield/masters/PROMPTS.md`, mirrored in `docs/store-assets-originals/PROMPTS.md`.
The title on the feature graphic is added afterwards in Fredoka SemiBold, never generated.
*Buzzfield > Render Store Art* (`StoreShots`) still renders an icon and feature graphic from the
models, as a fallback. Screenshots: the explicit PlayMode test `StoreScreenshots` with `BZ_SHOT_DIR` set
(1080x1920 frames with the HUD: garden 2 in bloom, garden 3 complete, garden 5 complete, the Hive).

| Asset | Spec | Source |
| --- | --- | --- |
| App icon | 512x512 PNG, 32-bit, max 1 MB; Play rounds the corners, keep the subject in the middle 80% | Flow: the bee hugging a honey drop before a honeycomb (1a), `icon_512.png` |
| Feature graphic | 1024x500 PNG or JPG, no transparency | Flow: the living garden (2a), hive left, flowers centre, title "Buzzfield / Bloom Idle" top right, `feature_1024x500_title.png` |
| Phone screenshots | 2 to 8, 9:16, 1080x1920; 4+ for game recommendations | captured in game |
| Promo video (optional) | YouTube link | recorded gameplay, shots after the Flow storyboard |
| yilkgames.com card | 1024x500 like the other cards in `yilkgames_web/assets/games/` | the feature graphic (`feature_1024x500_title.png`) |

## In-app products (Play Console › Monetize › Products)

Ids must match `StoreCatalog.asset` and `Buzzfield.Core.ProductIds`.

| Id | Type | Price (USD base) | What it does |
| --- | --- | --- | --- |
| `starter_pack` | consumable | 0.99 | 250 Dewdrops + 7200 s of the offline honey rate |
| `dew_80` | consumable | 0.99 | 80 Dewdrops |
| `dew_500` | consumable | 4.99 | 500 Dewdrops |
| `dew_1200` | consumable | 9.99 | 1200 Dewdrops |
| `dew_2600` | consumable | 19.99 | 2600 Dewdrops |
| `dew_7000` | consumable | 49.99 | 7000 Dewdrops |
| `remove_ads` | non-consumable | 2.99 | removes interstitials only; rewarded ads keep working (ad policy rule 7) |
| `permanent_2x_honey` | non-consumable | 4.99 | x2 honey forever, stacks with the rewarded boost |

Play Console has one kind of one-time product; consumable or not is decided by the game
(`StoreCatalog` type), not by the console.

## Ads (AdMob)

App and unit ids go to `AdSettings.asset` (live ids) once created. Development builds always
use Google's test units.

| Unit | Id | Frequency cap |
| --- | --- | --- |
| App (Android) "Buzzfield" | `ca-app-pub-9709993577664180~6836163163` (in `GoogleMobileAdsSettings.asset`) | |
| Rewarded - All Placements | `ca-app-pub-9709993577664180/2625455418` | none (ad policy rule 10: the game limits it) |
| Interstitial - Natural Break | `ca-app-pub-9709993577664180/8364867250` | 2 per 60 minutes, eCPM floor off |

The app shows "Review required / limited ad serving" until the Play listing is live and linked
in AdMob (App settings › Add store), like every other studio app before launch.

Game-side rules (`AdSettings.asset`): an interstitial only after a garden is completed or the
Queen moves, 1 s after the screen is calm, 4 min after any full-screen ad (rewarded included),
never before 20 min of play and the first Queen move, never after `remove_ads`.

## Firebase

Project `buzzfield-bloom-idle` (number 747796795174), Android app
`1:747796795174:android:f9388140724278de0f3be7`. Analytics and Crashlytics only.
`google-services.json` is gitignored (the repo is public); the backup lives in
`pictures/buzzfield/`. Without it a build still runs, only without Firebase.

## Data safety (saved 2026-11-24)

Firebase (Analytics, Crashlytics) processes data for the studio, so it counts as collected only;
AdMob uses it for its own ads, so what it receives is also shared. All required (not
ephemeral, users cannot opt out in every region).

| Data | Collected for | Shared for |
| --- | --- | --- |
| Approximate location (AdMob, from IP) | analytics, advertising, fraud prevention | advertising, fraud prevention |
| Purchase history (Play Billing, `dew_earn` from the store) | app functionality, analytics | - |
| Crash logs (Crashlytics) | app functionality, analytics | - |
| Diagnostics | app functionality, analytics, fraud prevention | advertising, fraud prevention |
| App interactions | analytics, advertising | advertising |
| Device or other IDs (advertising ID, app instance ID) | analytics, advertising, fraud prevention | advertising, fraud prevention |

Encrypted in transit: yes. Accounts: none, no outside sign-in. Data deletion URL:
`https://yilkgames.com/account-deletion/#data-only`. Target audience 16+ (not for children), so
the Families policy does not apply. If the SDK set changes (a new analytics or ads SDK), update
this table and the form.
