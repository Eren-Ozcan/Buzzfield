# Audio still to make

Working list for the sounds that are not generated yet. Full descriptions, format and loudness
rules are in `docs/audio.md`; this file only lists what is missing, with prompts ready to paste.

Drop each finished file into the folder shown, named exactly as shown (`_1`, `_2`... for extra
takes; all takes play at random). `SoundClipLinker` links it on import. Delete a row here once its
file is in.

**Format:** effects WAV 48 kHz 16-bit mono, trimmed so the sound starts on the first sample, with a
10-30 ms fade-out; loops and music WAV 48 kHz 16-bit stereo, seamless. Music and stingers in
F major. Use a generator plan that allows commercial use.

**Effect prompt spine** (put it before every prompt marked *spine* below):

> Sound effect for a cozy, cute casual mobile game about bees and a flower garden. Soft, warm,
> rounded and clean, gentle attack, no harsh high frequencies, dry with at most a very short
> natural tail, no music, no voices, no background noise.

## Placeholders in the project (2026-11-23)

Synthesised in code, not generated: `sfx_ui_tap_1/_2`, `sfx_honey_deposit_1/_2`,
`sfx_pollen_shake_1/_2`, `sfx_flower_bloom`, `sfx_bee_spawn_1/_2`. They make the game audible
and are to be replaced by generated takes under the same names (prompts in `docs/audio.md`;
the deposit and shake want 4 takes, the bee spawn 3). Everything below is still silent.

## Music — `Assets/_Project/Audio/Music/`

| File | Length | Prompt |
| --- | --- | --- |
| `mus_garden_loop.wav` | 2-3 min, seamless | Cozy, relaxing instrumental loop for a casual idle garden game. Warm fingerpicked acoustic guitar, soft wooden marimba melody, light pizzicato strings, gentle glockenspiel sparkles, soft shaker and brushed percussion, no drum kit. 92 BPM, F major, sunny, carefree and unhurried, like a slow afternoon in a meadow. Simple memorable melody that does not tire on repeat, no vocals, no big build-ups, seamless loop. |
| `stinger_garden_complete.wav` | 3-4 s | Short joyful celebration jingle for a cozy garden game: a rising marimba and glockenspiel arpeggio over pizzicato strings, ending on a bright F major chord with a soft sparkling chime and a light shaker roll. Gentle triumph, not a fanfare, no brass, no vocals. |
| `stinger_queen_move.wav` | 3-5 s | Short magical transition sting for a cozy garden game: a soft airy whoosh rising into a warm harp glissando and celesta chimes, settling on a calm F major chord with a gentle shimmer. Feels like a royal fresh start, regal but soft, no brass, no vocals. |

Later, optional (not wired in code yet): `mus_garden_loop_b`, 2-3 min — Same cozy garden game style
as a warm acoustic loop: ukulele and soft felt piano carry the melody, marimba answers, pizzicato
strings and light glockenspiel, soft brushed percussion. 92 BPM, F major, a touch dreamier and more
open, no vocals, seamless loop.

## Ambience and swarm — `Assets/_Project/Audio/Ambience/`

Seamless stereo loops, no spine.

| File | Length | Prompt |
| --- | --- | --- |
| `amb_dry_loop.wav` | 40-60 s | Quiet ambience of a sleepy, dry meadow on a calm morning: a soft breeze through dry grass, faint rustling, one very distant bird now and then. Sparse and calm, no insects buzzing, no water, no wind gusts, seamless loop. |
| `amb_bloom_loop.wav` | 40-60 s | Gentle ambience of a lush flower garden on a sunny afternoon: soft cheerful songbirds at a distance, leaves rustling in a light breeze, a calm warm atmosphere. No insects buzzing, no water, no people, seamless loop. |
| `bee_swarm_loop_small.wav` | 8-15 s | A soft, warm, low humming of two or three cute bees flying around nearby, rounded and gentle like a purr, no sharp buzz, seamless loop. |
| `bee_swarm_loop_medium.wav` | 8-15 s | A soft busy hum of a small swarm of cute bees in a garden, warm low tone with gentle movement, rounded, never harsh, seamless loop. |
| `bee_swarm_loop_large.wav` | 8-15 s | A full but soft hum of a big friendly bee swarm at a distance, warm and smooth like a gentle drone with slow movement, no sharp buzzing, seamless loop. |

## Effects — `Assets/_Project/Audio/SFX/` (all with the spine)

| File | Length | Takes | Prompt |
| --- | --- | --- | --- |
| `sfx_bee_evolve` | 1-1.5 s | 1 | Three little bees swirl together and merge: a short soft swirling whoosh that gathers into a bright magical "pop" with rising sparkling chimes, rewarding and cute. |
| `sfx_sprout_pop` | 0.3-0.5 s | 2 | A tiny green sprout pops out of soft soil: a gentle muffled earthy pop with a small bouncy pluck, cute and short. |
| `sfx_jelly_gain` | 0.8-1.2 s | 1 | Royal reward: a warm, soft shimmering sparkle with a short ascending harp phrase ending on a bright note, precious and gentle. |
| `sfx_ability_buy` | 0.6-1 s | 1 | A royal upgrade unlocks: a soft wooden click followed by a short ascending celesta and harp flourish with a light sparkle, elegant and satisfying. |
| `sfx_ui_refused` | 0.15-0.25 s | 1 | A gentle "not yet" for a cute game: two quick soft low wooden knocks, falling slightly in pitch, friendly and not harsh, very short. |
| `sfx_ui_open` | 0.15-0.3 s | 1 | A soft airy whoosh rising into a tiny bubbly pop, light and quick. |
| `sfx_ui_close` | 0.15-0.3 s | 1 | A soft airy whoosh falling away, light and quick. |
| `sfx_upgrade_buy` | 0.3-0.5 s | 2 | A satisfying small purchase in a cozy honey game: a thick sweet honey "glug" with a light bright coin chime on top, short and rewarding. |
| `sfx_honey_collect` | 1-1.5 s | 1 | Collecting a big pot of honey: a warm rich pour of honey with a cascade of soft bright coin chimes and a sparkling finish, generous and happy. |
| `sfx_goal_claim` | 0.8-1.2 s | 1 | A small achievement is collected: a bright cheerful two-note chime rising (C then F) on glockenspiel with a soft sparkle and a light honey "glug" underneath, rewarding and short. |
| `sfx_reward` | 0.8-1.2 s | 1 | A bonus is granted: an uplifting short sparkle sweep with bright glockenspiel and a soft "whoosh-ding", cheerful and light. |
| `sfx_purchase_success` | 1.5-2 s | 1 | A heartfelt thank-you sting: a warm, bright sparkle with a short rising marimba and glockenspiel phrase ending on a happy F major chord, celebratory but gentle. |
| `sfx_dew_gain` | 0.6-1 s | 1 | A few small crystal gems land in a jar: bright clear glassy chimes, a soft water-drop "plink" and a gentle shimmer in F major, precious and light, short. |
| `sfx_butterfly_appear` | 0.6-1 s | 1 | A delicate butterfly flutters in: a soft airy fluttering of light wings with a gentle rising harp shimmer, magical and very soft, short. |
| `sfx_butterfly_catch` | 0.8-1.2 s | 1 | A lucky catch in a cozy garden game: a bright playful "pop" bursting into a cascade of soft sparkling chimes in F major and a light fluttering whoosh, joyful and generous. |

With two or more takes, name them `_1`, `_2`; with one take, no suffix (`sfx_bee_evolve.wav`).
