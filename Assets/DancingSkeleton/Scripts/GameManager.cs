using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DancingSkeleton
{
    public enum Phase { Arrival, Explore, Escape, Done }

    /// <summary>Owns the temple's story flow, progression and checkpoints.</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }

        [Header("Progress")]
        public int totalNotes = 7;
        public int totalKeys = 2;
        public int notes, keys;
        public bool[] moves = new bool[4];
        public Phase phase = Phase.Arrival;
        public float escapeSeconds = 75f;

        [Header("Scene references (set by the scene builder)")]
        public PlayerController player;
        public ThirdPersonCamera cam;
        public CharacterAnimator bonelord;
        public Transform bonelordAside;
        public CharacterAnimator dj;
        public SimonPad simon;
        public Transform musicBox;
        public Pickup musicBoxKey, djKey, crown;
        public Gate gateEast, gateWest, gateNorth, gateExit;
        public GameObject[] escapeMinions;
        public Transform spawnStart, spawnTreasure;
        public GameObject rockPrefab;

        bool cutscene, paused, introDone, finalDone, musicBoxOpened, djDone;
        Vector3 checkpoint; float checkpointYaw;
        float escapeLeft, nextRock, startTime;
        readonly List<Pickup> collectedNotes = new List<Pickup>();
        Interactable[] interactables;
        Interactable focused;

        public static bool CinematicMode;   // set by the trailer director: no HUD, no story flow

        public bool InputLocked => CinematicMode || cutscene || paused
                                   || (GameUI.I != null && (GameUI.I.DialogueActive || Time.frameCount - GameUI.I.LastClosedFrame < 3))
                                   || (DanceBattle.I != null && DanceBattle.I.Active);

        void Awake()
        {
            I = this;
            gameObject.AddComponent<GameUI>();
            gameObject.AddComponent<DanceBattle>();
            gameObject.AddComponent<TouchControls>();
            TouchInput.Clear();
            Time.timeScale = 1;
        }

        IEnumerator Start()
        {
            GameStats.Reset();
            startTime = Time.time;
            interactables = FindObjectsByType<Interactable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (musicBoxKey) musicBoxKey.gameObject.SetActive(false);
            if (djKey) djKey.gameObject.SetActive(false);
            foreach (var m in escapeMinions) if (m) m.SetActive(false);
            if (bonelord) bonelord.Play("lie");
            checkpoint = spawnStart.position; checkpointYaw = spawnStart.eulerAngles.y;
            cam.target = player.transform; cam.SnapBehind();
            AudioSynth.I.Play(Track.Temple);
            Objective("Explore the temple and find the legendary Golden Crown.");
            if (CinematicMode) { GameUI.I.SetCinematic(true); yield break; }

            cutscene = true;
            yield return GameUI.I.FadeTo(0, 2f);
            cutscene = false;
            GameUI.I.Say(() =>
                {
                    StartCoroutine(SlamEntrance());
                },
                ("You", "So this is it... the lost Temple of King Mambo the Magnificent."),
                ("You", "Legend says his Golden Crown is hidden somewhere inside. Along with a 'guardian who never sleeps'."),
                ("You", "Probably just a spooky story to scare off treasure hunters. Like me."));
        }

        IEnumerator SlamEntrance()
        {
            yield return new WaitForSeconds(0.3f);
            AudioSynth.I.Sfx("gate", 1f, 0.8f);
            cam.Shake(1f);
            yield return new WaitForSeconds(1.2f);
            GameUI.I.Say(null, ("You", "...and the entrance just sealed itself shut. Of course it did."),
                ("You", "(Read the stone tablet. Press E near things to interact.)"));
            phase = Phase.Explore;
        }

        string currentObjective = "";
        void Objective(string s) { currentObjective = s; GameUI.I.SetObjective(s); }
        void RestoreObjective() => GameUI.I.SetObjective(currentObjective);
        public bool Paused => paused;
        public float EscapeLeft => escapeLeft;
        public void SetPausedForTest(bool p) => SetPaused(p);
        public void Resume() => SetPaused(false);
        public void RestartTemple() { Time.timeScale = 1; SceneManager.LoadScene(SceneManager.GetActiveScene().name); }
        public void ToMainMenu() { Time.timeScale = 1; SceneManager.LoadScene("MainMenu"); }

        public void RestoreMusic() => AudioSynth.I.Play(phase == Phase.Escape ? Track.Escape : Track.Temple);

        int MovesKnown() { int n = 0; foreach (var b in moves) if (b) n++; return n; }

        // ------------------------------------------------------------------ update loop
        void Update()
        {
            if (CinematicMode) { GameUI.I.SetHud(notes, totalNotes, keys, totalKeys, moves); return; }
            GameUI.I.SetHud(notes, totalNotes, keys, totalKeys, moves);
            GameUI.I.ShowBook(GameInput.MoveBook && !paused && !finalInProgress);

            if (GameInput.Pause && !DanceBattle.I.Active) SetPaused(!paused);
            if (paused)
            {
                if (GameInput.KeyDown(UnityEngine.InputSystem.Key.M)) { Time.timeScale = 1; SceneManager.LoadScene("MainMenu"); }
                if (GameInput.KeyDown(UnityEngine.InputSystem.Key.R)) { Time.timeScale = 1; SceneManager.LoadScene(SceneManager.GetActiveScene().name); }
                if (GameInput.KeyDown(UnityEngine.InputSystem.Key.Q)) Application.Quit();
                return;
            }
            // keyboard & mouse: lock the cursor for mouse-look; touch controls need a free pointer
            bool touch = TouchInput.Enabled;
            Cursor.lockState = touch ? CursorLockMode.None : CursorLockMode.Locked; Cursor.visible = touch;

            // interaction prompt
            focused = null;
            if (!InputLocked)
            {
                float best = float.MaxValue;
                foreach (var it in interactables)
                {
                    if (it == null || !it.isActiveAndEnabled) continue;
                    if (!it.InRange(player.transform.position)) continue;
                    float d = (it.transform.position - player.transform.position).sqrMagnitude;
                    if (d < best) { best = d; focused = it; }
                }
            }
            // Browsers only grant mouse capture after a click (and Esc releases it), so say so when it isn't captured.
            bool needClick = Application.platform == RuntimePlatform.WebGLPlayer && !touch && Cursor.lockState != CursorLockMode.Locked && !AutoTest.Active;
            GameUI.I.SetPrompt(focused != null ? (TouchInput.Enabled ? $"Tap USE:  {focused.prompt}" : $"[E]  {focused.prompt}") : needClick ? "Click the game to look around with the mouse" : "");
            if (focused != null && GameInput.Interact) { player.Face(focused.transform.position); focused.Use(); }

            if (phase == Phase.Escape && !InputLocked)
            {
                escapeLeft -= Time.deltaTime;
                GameUI.I.SetTimer($"ESCAPE!  {Mathf.CeilToInt(Mathf.Max(0, escapeLeft))}");
                if (Time.time > nextRock) { nextRock = Time.time + Random.Range(0.6f, 1.4f); DropRock(); }
                if (Random.value < 0.01f) cam.Shake(0.4f);
                if (escapeLeft <= 0) StartCoroutine(Collapse());
            }
        }

        bool finalInProgress;

        void SetPaused(bool p)
        {
            paused = p;
            Time.timeScale = p ? 0 : 1;
            GameUI.I.ShowPause(p);
            bool free = p || TouchInput.Enabled;
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = free;
        }

        void OnApplicationFocus(bool f) { if (!f && !paused && !AutoTest.Active && !CinematicMode && phase != Phase.Done && Application.isPlaying && !Application.isEditor) SetPaused(true); }

        // ------------------------------------------------------------------ pickups
        public void Collect(Pickup p)
        {
            switch (p.kind)
            {
                case PickupKind.Note:
                    notes++;
                    collectedNotes.Add(p);
                    p.gameObject.SetActive(false);
                    AudioSynth.I.Sfx("note", 0.9f);
                    GameUI.I.Toast(notes >= totalNotes
                        ? $"All {totalNotes} musical notes! The music box in the Gallery can play now."
                        : $"Musical note found! ({notes}/{totalNotes})", 2.5f);
                    break;
                case PickupKind.Key:
                    keys++;
                    p.gameObject.SetActive(false);
                    AudioSynth.I.Sfx("key", 1f);
                    GameUI.I.Toast($"You got the {p.keyName}! ({keys}/{totalKeys} ancient keys)", 3f);
                    if (keys >= totalKeys) Objective(MovesKnown() >= 4 ? "Return to Sir Rattleton for the Grand Dance-Off!" : "Learn every dance move, then challenge Sir Rattleton.");
                    break;
                case PickupKind.Crown:
                    p.gameObject.SetActive(false);
                    StartCoroutine(BeginEscape());
                    break;
            }
        }

        // ------------------------------------------------------------------ zones
        public void OnZone(string id, ZoneTrigger z)
        {
            if (id.StartsWith("cp_"))
            {
                checkpoint = z.transform.position; checkpointYaw = z.transform.eulerAngles.y;
                return;
            }
            switch (id)
            {
                case "hub_intro":
                    if (!introDone) StartCoroutine(BonelordIntro());
                    break;
                case "gallery_hint":
                    GameUI.I.Toast("The Gallery of Lost Notes. Careful - the skeletons here LOVE to dance.", 3f);
                    break;
                case "disco_hint":
                    GameUI.I.Toast("A disco. In an ancient temple. Sure. Why not.", 3f);
                    break;
                case "exit":
                    if (phase == Phase.Escape) StartCoroutine(Win());
                    break;
            }
        }

        // ------------------------------------------------------------------ Sir Rattleton, the guardian
        IEnumerator BonelordIntro()
        {
            introDone = true;
            cutscene = true;
            player.Anim.Play("idle");
            cam.FrameDuo(player.transform, bonelord.transform);
            AudioSynth.I.Play(Track.None);
            yield return new WaitForSeconds(0.6f);
            AudioSynth.I.Sfx("rattle", 1f, 0.8f);
            float t = bonelord.PlayOnce("awaken", "idle");
            yield return new WaitForSeconds(Mathf.Min(t, 3f));
            AudioSynth.I.Sfx("rattle", 1f, 1.1f);
            bonelord.PlayOnce("taunt", "idle");
            AudioSynth.I.Play(Track.Temple);
            cutscene = false;
            GameUI.I.Say(() => TeachIntroMove(),
                ("???", "HALT, INTRUDER!"),
                ("Sir Rattleton", "I am Sir Rattleton, Eternal Guardian of King Mambo's treasure! None shall pass!"),
                ("You", "...are you going to attack me?"),
                ("Sir Rattleton", "ATTACK? How barbaric. No. I am going to do something far more terrifying."),
                ("Sir Rattleton", "I am going to DANCE AT YOU."),
                ("Sir Rattleton", "King Mambo sealed this temple with the magic of RHYTHM. Only a true dancer may claim his crown."),
                ("Sir Rattleton", "Lesson one: the FEMUR SHUFFLE. Watch my bones, then copy me with the ARROW KEYS!"));
        }

        void TeachIntroMove()
        {
            DanceBattle.I.Begin(BattleMode.Teach, bonelord, "Sir Rattleton", new[] { 0 }, 3, 6f, won =>
            {
                if (!won)
                {
                    GameUI.I.Say(TeachIntroMove, ("Sir Rattleton", "Hah! Your bones are clearly still inside your body. Embarrassing. AGAIN!"));
                    return;
                }
                moves[0] = true;
                GameUI.I.Say(() =>
                    {
                        gateEast.Open(); gateWest.Open();
                        Objective("Collect 7 musical notes, find 2 ancient keys, and learn all 4 dance moves.");
                        GameUI.I.Toast($"The side gates opened! ({GameInput.BookHint} to check your Move Book)", 4f);
                    },
                    ("Sir Rattleton", "Not bad... for a squishy one."),
                    ("Sir Rattleton", "Very well. The treasure gate needs TWO ancient keys and a dancer who knows ALL FOUR royal moves."),
                    ("Sir Rattleton", "My minions in the Gallery hid the King's 7 musical notes. Put them in the music box and it'll cough up a key."),
                    ("Sir Rattleton", "DJ Skelly in the Disco Crypt has the other key. He'll only give it to someone with real rhythm."),
                    ("Sir Rattleton", "Oh, and my minions know moves too. If they catch you, they'll challenge you. Win, and you learn their move."),
                    ("Sir Rattleton", "Lose, and... well, it's just very embarrassing for you. Now go! Shoo! Boogie!"));
            });
        }

        void BonelordTalk()
        {
            if (!introDone) return;
            if (finalDone)
            {
                GameUI.I.Say(null, ("Sir Rattleton", phase == Phase.Escape ? "WHY ARE YOU STILL HERE? RUN! THE EXIT IS SOUTH!" : "The crown awaits, dancer. Go on, it's right through there."));
                return;
            }
            int known = MovesKnown();
            if (keys < totalKeys || known < moves.Length)
            {
                var missing = new List<string>();
                if (keys < totalKeys) missing.Add($"{totalKeys - keys} more ancient key{(totalKeys - keys > 1 ? "s" : "")}");
                if (known < moves.Length) missing.Add($"{moves.Length - known} more dance move{(moves.Length - known > 1 ? "s" : "")}");
                string hint = !moves[1] || !moves[2] ? "Let the Gallery minions catch you - they'll teach you their moves if you win." :
                              !moves[3] ? "DJ Skelly in the Disco Crypt knows the Skull Spin." :
                              notes < totalNotes ? $"You still need {totalNotes - notes} musical notes for the music box." : "Check the music box and the disco!";
                GameUI.I.Say(null,
                    ("Sir Rattleton", $"Not yet, fleshling! You still need {string.Join(" and ", missing)}."),
                    ("Sir Rattleton", hint));
                return;
            }
            GameUI.I.Say(StartFinal,
                ("Sir Rattleton", "Two keys... four moves... could it be? A TRUE DANCER?"),
                ("Sir Rattleton", "Then face me in the GRAND DANCE-OFF! I'll shout the moves - you dance them FROM MEMORY. No Move Book!"),
                ("You", "...I should have studied."));
        }

        void StartFinal()
        {
            var order = new List<int> { 0, 1, 2, 3 };
            for (int i = 0; i < order.Count; i++) { int j = Random.Range(i, order.Count); (order[i], order[j]) = (order[j], order[i]); }
            finalInProgress = true;
            DanceBattle.I.Begin(BattleMode.Final, bonelord, "Sir Rattleton", order.ToArray(), 3, 5f, won =>
            {
                finalInProgress = false;
                if (!won)
                {
                    GameUI.I.Say(null, ("Sir Rattleton", $"HA! You've got two left feet AND the wrong femurs! Study your Move Book ({GameInput.BookHint.ToLower()}) and come back!"));
                    return;
                }
                finalDone = true;
                StartCoroutine(OpenTreasure());
            });
        }

        IEnumerator OpenTreasure()
        {
            cutscene = true;
            AudioSynth.I.Sfx("rattle", 1f, 0.7f);
            bonelord.PlayOnce("cheer", "idle");
            yield return new WaitForSeconds(1f);
            // Sir Rattleton steps aside
            Vector3 from = bonelord.transform.position, to = bonelordAside.position;
            bonelord.Play("walk");
            float t = 0;
            while (t < 1) { t += Time.deltaTime / 1.5f; bonelord.transform.position = Vector3.Lerp(from, to, t); var d = to - from; d.y = 0; if (d.sqrMagnitude > 0.01f) bonelord.transform.rotation = Quaternion.LookRotation(d); yield return null; }
            bonelord.transform.rotation = bonelordAside.rotation;
            bonelord.Play("idle");

            gateNorth.Open();
            cutscene = false;
            GameUI.I.Say(() => Objective("Claim the Golden Crown in the Treasure Chamber!"),
                ("Sir Rattleton", "*sniff* That was... beautiful. 400 years I've waited for a dance partner like you."),
                ("Sir Rattleton", "The two keys turn, the gate opens! The crown is yours, dancer."),
                ("Sir Rattleton", "Just, uh... don't think too hard about what happens when you lift it off the pedestal."));
        }

        // ------------------------------------------------------------------ interactions
        public void OnInteract(string id, Interactable it)
        {
            switch (id)
            {
                case "bonelord": BonelordTalk(); break;
                case "musicbox": MusicBox(); break;
                case "dj": DjTalk(); break;
            }
        }

        void MusicBox()
        {
            if (musicBoxOpened) { GameUI.I.Say(null, ("You", "The music box is empty now. It still hums the King's song.")); return; }
            if (notes < totalNotes)
            {
                GameUI.I.Say(null, ("You", $"A golden music box with {totalNotes} note-shaped slots. I have {notes}. I need {totalNotes - notes} more."));
                return;
            }
            musicBoxOpened = true;
            StartCoroutine(PlayMusicBox());
        }

        IEnumerator PlayMusicBox()
        {
            cutscene = true;
            player.Anim.PlayOnce("interact", "idle");
            for (int i = 0; i < 7; i++) { AudioSynth.I.Sfx("tile" + (i % 4), 0.8f, 1f + i * 0.06f); yield return new WaitForSeconds(0.25f); }
            AudioSynth.I.Sfx("key", 1f);
            musicBoxKey.transform.position = musicBox.position + musicBox.forward * 1.9f + Vector3.up * 1.2f;
            musicBoxKey.ResetHome();
            musicBoxKey.gameObject.SetActive(true);
            cutscene = false;
            GameUI.I.Toast("The music box plays the King's song... and a key pops out!", 3f);
        }

        void DjTalk()
        {
            if (djDone) { GameUI.I.Say(null, ("DJ Skelly", "You're always welcome on my dance floor, fleshy. Wicka-wicka!")); return; }
            if (simon.Running) return;
            if (simon.Completed) { TeachSkullSpin(); return; }
            simon.onAbort = RestoreObjective;
            GameUI.I.Say(() => simon.StartGame(() => { RestoreObjective(); GameUI.I.Say(TeachSkullSpin,
                    ("DJ Skelly", "WHOA. Ok. OK! You've got feet AND rhythm. Rare combo down here."),
                    ("DJ Skelly", "For a finale, I'll teach you my signature: the SKULL SPIN!")); }),
                ("DJ Skelly", "Yo yo yo! Welcome to the Disco Crypt! I'm DJ Skelly, I spin records AND my own head."),
                ("You", "I'm looking for an ancient key."),
                ("DJ Skelly", "This key? It goes to whoever can follow my beat. See this floor? It's a dance pad. A HUGE one."),
                ("DJ Skelly", "I light up the tiles - you stomp them in the same order. Three rounds. To stomp the same tile twice, jump!"),
                ("DJ Skelly", "Drop the beat!"));
        }

        void TeachSkullSpin()
        {
            DanceBattle.I.Begin(BattleMode.Teach, dj, "DJ Skelly", new[] { 3 }, 3, 6f, won =>
            {
                if (!won) { GameUI.I.Say(TeachSkullSpin, ("DJ Skelly", "Nah nah nah. It's a CIRCLE, my dude. Again!")); return; }
                moves[3] = true;
                djDone = true;
                djKey.transform.position = dj.transform.position + dj.transform.forward * 3.6f + Vector3.up * 1.2f;
                djKey.ResetHome();
                djKey.gameObject.SetActive(true);
                GameUI.I.Say(null, ("DJ Skelly", "You learned the SKULL SPIN! And here's the key. Don't spend it all in one lock."));
            });
        }

        // ------------------------------------------------------------------ minions
        public void MinionCaught(DanceMinion m)
        {
            var anim = m.GetComponent<CharacterAnimator>();
            if (phase == Phase.Escape)
            {
                var known = new List<int>(); for (int i = 0; i < moves.Length; i++) if (moves[i]) known.Add(i);
                int mv = known.Count > 0 ? known[Random.Range(0, known.Count)] : 0;
                DanceBattle.I.Begin(BattleMode.Challenge, anim, m.displayName, new[] { mv }, 1, 3.5f, won =>
                {
                    m.Stun(won ? 10f : 4f);
                    if (!won) GameUI.I.Toast("No time to be embarrassed - RUN!", 2f);
                });
                return;
            }

            bool teach = m.teachMove >= 0 && !moves[m.teachMove];
            int move = m.teachMove >= 0 ? m.teachMove : 0;
            if (teach)
            {
                GameUI.I.Say(() => DanceBattle.I.Begin(BattleMode.Teach, anim, m.displayName, new[] { move }, 3, 6f, won => AfterMinion(m, won, move)),
                    (m.displayName, MinionGreeting(move)));
            }
            else
            {
                DanceBattle.I.Begin(BattleMode.Challenge, anim, m.displayName, new[] { move }, 2, 4f, won => AfterMinion(m, won, -1));
            }
        }

        static string MinionGreeting(int move)
        {
            switch (move)
            {
                case 1: return "Caught you! Nobody walks through MY gallery without doing the RATTLE RUMBA. Watch closely!";
                case 2: return "Freeze, fleshling! It's time for the PELVIS POP. My pelvis is literally all I have. Watch!";
                default: return "Dance with me!";
            }
        }

        void AfterMinion(DanceMinion m, bool won, int learned)
        {
            if (won)
            {
                if (learned >= 0)
                {
                    moves[learned] = true;
                    GameUI.I.Toast($"New move learned: {MoveLibrary.Moves[learned].name}!  ({GameInput.BookHint} for the Move Book)", 3.5f);
                }
                m.Stun(15f);
                if (keys >= totalKeys && MovesKnown() >= 4) Objective("Return to Sir Rattleton for the Grand Dance-Off!");
                return;
            }
            m.Stun(6f);
            // losing costs a note (it flies back to where it was found) and sends you to the room entrance
            if (!musicBoxOpened && collectedNotes.Count > 0)
            {
                var n = collectedNotes[collectedNotes.Count - 1];
                collectedNotes.RemoveAt(collectedNotes.Count - 1);
                notes--;
                n.transform.position = n.HomePosition;
                n.gameObject.SetActive(true);
                GameUI.I.Toast("You were laughed out of the room... and dropped a note! It flew back to where you found it.", 3.5f);
            }
            else GameUI.I.Toast("You were laughed out of the room!", 2.5f);
            StartCoroutine(FadeRespawn());
        }

        IEnumerator FadeRespawn()
        {
            cutscene = true;
            yield return GameUI.I.FadeTo(1, 0.4f);
            player.Teleport(checkpoint, checkpointYaw);
            cam.SnapBehind();
            yield return GameUI.I.FadeTo(0, 0.4f);
            cutscene = false;
        }

        public void RespawnPlayer() { StartCoroutine(FadeRespawn()); }

        // ------------------------------------------------------------------ the escape
        IEnumerator BeginEscape()
        {
            cutscene = true;
            player.Anim.PlayOnce("cheer", "idle");
            AudioSynth.I.Sfx("win", 1f);
            GameUI.I.Toast("THE GOLDEN CROWN IS YOURS!", 3f);
            yield return new WaitForSeconds(1.5f);
            AudioSynth.I.Sfx("gate", 1f, 0.6f);
            cam.Shake(1.5f);
            yield return new WaitForSeconds(0.8f);
            cutscene = false;
            GameUI.I.Say(() =>
                {
                    phase = Phase.Escape;
                    escapeLeft = escapeSeconds;
                    gateExit.Open();
                    foreach (var m in escapeMinions) if (m) m.SetActive(true);
                    AudioSynth.I.Play(Track.Escape);
                    Objective("ESCAPE THE TEMPLE! Run back through the hall to the entrance (south)!");
                    checkpoint = spawnTreasure.position; checkpointYaw = spawnTreasure.eulerAngles.y;
                },
                ("Sir Rattleton", "(from the hall) OH NO. The crown left the pedestal! The temple is going to COLLAPSE!"),
                ("Sir Rattleton", "The entrance is open - RUN! My minions want one last dance before the roof falls in, so dodge them!"),
                ("Sir Rattleton", "And, uh... could you take me with you? I've always wanted to dance at a real party."));
        }

        void DropRock()
        {
            if (rockPrefab == null) return;
            Vector3 p = player.transform.position + new Vector3(Random.Range(-5f, 5f), 9f, Random.Range(-5f, 5f));
            var r = Instantiate(rockPrefab, p, Random.rotation);
            r.SetActive(true);
            r.transform.localScale *= Random.Range(0.6f, 1.3f);
            Destroy(r, 4f);
        }

        IEnumerator Collapse()
        {
            phase = Phase.Arrival; // stop the timer while we reset
            cutscene = true;
            GameStats.collapses++;
            AudioSynth.I.Sfx("gate", 1f, 0.5f);
            cam.Shake(2f);
            yield return GameUI.I.FadeTo(1, 1f);
            GameUI.I.Toast("The temple collapsed on you!\n...but Sir Rattleton moonwalks so hard that time rewinds. Try again!", 4.5f);
            player.Teleport(spawnTreasure.position, spawnTreasure.eulerAngles.y);
            cam.SnapBehind();
            foreach (var m in escapeMinions) if (m) { var dm = m.GetComponent<DanceMinion>(); if (dm) dm.Stun(3f); }
            yield return new WaitForSeconds(2.5f);
            yield return GameUI.I.FadeTo(0, 0.8f);
            escapeLeft = escapeSeconds;
            phase = Phase.Escape;
            cutscene = false;
        }

        IEnumerator Win()
        {
            phase = Phase.Done;
            cutscene = true;
            GameStats.runTime = Time.time - startTime;
            GameUI.I.SetTimer("");
            AudioSynth.I.Sfx("win", 1f);
            GameUI.I.Toast("YOU ESCAPED!", 3f);
            yield return new WaitForSeconds(1.2f);
            yield return GameUI.I.FadeTo(1, 1.2f);
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            SceneManager.LoadScene("Victory");
        }
    }
}
