using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DancingSkeleton
{
    public enum BattleMode
    {
        Teach,      // skeleton shows a new move, you copy it twice
        Challenge,  // a move you know (or are shown), once, under time pressure
        Final       // the Grand Dance-Off: move names only, from memory
    }

    /// <summary>Runs a dance-off between the player and a skeleton.</summary>
    public class DanceBattle : MonoBehaviour
    {
        public static DanceBattle I { get; private set; }
        public bool Active { get; private set; }

        /// <summary>Stops a battle immediately (trailer cuts).</summary>
        public void Cancel()
        {
            StopAllCoroutines();
            Active = false;
            Expected = null;
            GameUI.I.BattleShow(false);
            GameUI.I.BattleArrows(null, null);
        }

        float autoT;
        /// <summary>The arrow the battle is waiting for right now (null while the skeleton demonstrates). Used by tests.</summary>
        public Arrow? Expected { get; private set; }
        void Awake() { I = this; }

        public void Begin(BattleMode mode, CharacterAnimator opponent, string opponentName, int[] moveIds, int lives, float timePerMove, Action<bool> done)
        {
            StartCoroutine(Run(mode, opponent, opponentName, moveIds, lives, timePerMove, done));
        }

        IEnumerator Run(BattleMode mode, CharacterAnimator opp, string oppName, int[] moveIds, int lives, float timePerMove, Action<bool> done)
        {
            Active = true;
            var ui = GameUI.I;
            var player = PlayerController.I;
            AudioSynth.I.Play(Track.Battle);
            ThirdPersonCamera.I.FrameDuo(player.transform, opp.transform);
            player.Face(opp.transform.position);
            var oppT = opp.transform;
            var d = player.transform.position - oppT.position; d.y = 0;
            if (d.sqrMagnitude > 0.01f) oppT.rotation = Quaternion.LookRotation(d);
            player.Anim.Play("dance_loop"); player.Anim.SetGroove(0.6f);
            opp.Play("dance_loop"); opp.SetGroove(1f);

            string title = mode == BattleMode.Final ? "THE GRAND DANCE-OFF" : mode == BattleMode.Teach ? "DANCE LESSON" : "DANCE CHALLENGE!";
            ui.BattleShow(true);
            ui.BattleSet(title, oppName, "Get ready...", lives);
            ui.BattleArrows(null, null);
            ui.BattleTimer(1);
            yield return new WaitForSeconds(1.2f);

            bool won = true;
            for (int m = 0; m < moveIds.Length && won; m++)
            {
                var move = MoveLibrary.Moves[moveIds[m]];
                var combo = move.combo;
                int reps = mode == BattleMode.Teach ? 2 : 1;
                bool hidden = mode == BattleMode.Final;
                string header = mode == BattleMode.Final ? $"Move {m + 1}/{moveIds.Length}:  \"{move.name.ToUpper()}!\"" : move.name;

                // the skeleton demonstrates (not in the final - you should know them by now!)
                if (!hidden)
                {
                    ui.BattleSet(title, header, $"{oppName} shows you how it's done...", lives);
                    var st = new int[combo.Length];
                    for (int i = 0; i < combo.Length; i++)
                    {
                        for (int k = 0; k < st.Length; k++) st[k] = k < i ? 1 : 0;
                        st[i] = 2;
                        ui.BattleArrows(combo, st);
                        opp.StepForArrow(combo[i]);
                        AudioSynth.I.Sfx("tile" + (int)combo[i], 0.7f);
                        yield return new WaitForSeconds(mode == BattleMode.Teach ? 0.6f : 0.45f);
                    }
                    yield return new WaitForSeconds(0.3f);
                }
                else
                {
                    ui.BattleSet(title, header, $"{oppName} shouts the move. Dance it from memory!", lives);
                    opp.PlayOnce("taunt", "dance_loop");
                    AudioSynth.I.Sfx("rattle", 0.7f);
                    yield return new WaitForSeconds(0.9f);
                }

                for (int r = 0; r < reps && won; r++)
                {
                    bool repDone = false;
                    while (!repDone && won)
                    {
                        string status = reps > 1 ? (r == 0 ? "Your turn! Copy the move." : "Again! Show me you've got it!") : "Your turn!";
                        ui.BattleSet(title, header, status, lives);
                        int idx = 0;
                        var st = new int[combo.Length];
                        float t = timePerMove;
                        bool failed = false;
                        while (idx < combo.Length && !failed)
                        {
                            for (int k = 0; k < st.Length; k++) st[k] = k < idx ? 1 : (hidden ? 3 : 0);
                            if (!hidden) st[idx] = 2;
                            ui.BattleArrows(combo, st);
                            t -= Time.deltaTime;
                            ui.BattleTimer(t / timePerMove);
                            if (t <= 0) { failed = true; ui.BattleStatus("Too slow, bone-head!"); break; }
                            Expected = combo[idx];
                            if (Time.timeScale == 0f) { yield return null; continue; }
                            bool pressed = GameInput.ArrowPressed(out var a);
                            if (AutoTest.Active) { autoT += Time.deltaTime; if (autoT > 0.35f) { autoT = 0; pressed = true; a = AutoTest.ForceLose ? (Arrow)(((int)combo[idx] + 1) % 4) : combo[idx]; } }
                            if (pressed)
                            {
                                if (a == combo[idx])
                                {
                                    AudioSynth.I.Sfx("tile" + (int)a, 0.8f);
                                    player.Anim.StepForArrow(a);
                                    idx++;
                                }
                                else
                                {
                                    failed = true;
                                    st[idx] = 4; ui.BattleArrows(combo, st);
                                    ui.BattleStatus(WrongQuip());
                                }
                            }
                            yield return null;
                        }

                        Expected = null;
                        if (!failed)
                        {
                            for (int k = 0; k < st.Length; k++) st[k] = 1;
                            ui.BattleArrows(combo, st);
                            ui.BattleStatus(GoodQuip());
                            AudioSynth.I.Sfx("good", 0.8f);
                            opp.PlayOnce("cheer", "dance_loop");
                            repDone = true;
                            yield return new WaitForSeconds(0.8f);
                        }
                        else
                        {
                            AudioSynth.I.Sfx("bad", 0.7f);
                            player.Anim.PlayOnce("hit", "dance_loop");
                            opp.PlayOnce("taunt", "dance_loop");
                            lives--;
                            ui.BattleSet(title, header, ui == null ? "" : WrongQuip(), lives);
                            yield return new WaitForSeconds(1.1f);
                            if (lives <= 0) won = false;
                            else if (!hidden && mode != BattleMode.Final)
                            {
                                // show it again
                                var st2 = new int[combo.Length];
                                for (int i = 0; i < combo.Length; i++)
                                {
                                    for (int k = 0; k < st2.Length; k++) st2[k] = k < i ? 1 : 0;
                                    st2[i] = 2; ui.BattleArrows(combo, st2);
                                    opp.StepForArrow(combo[i]);
                                    AudioSynth.I.Sfx("tile" + (int)combo[i], 0.6f);
                                    yield return new WaitForSeconds(0.5f);
                                }
                            }
                        }
                    }
                }
            }

            if (won)
            {
                ui.BattleSet(title, "YOU WIN!", mode == BattleMode.Teach ? $"Move learned! ({GameInput.BookHint} to see your Move Book)" : "The skeleton is speechless. (It has no tongue.)", lives);
                AudioSynth.I.Sfx("win", 0.9f);
                player.Anim.PlayOnce("cheer", "idle");
                GameStats.battlesWon++;
            }
            else
            {
                ui.BattleSet(title, "YOU LOSE!", "The skeleton rattles with laughter.", 0);
                AudioSynth.I.Sfx("lose", 0.9f);
                AudioSynth.I.Sfx("rattle", 0.8f);
                opp.PlayOnce("cheer", "dance_loop");
                player.Anim.PlayOnce("hit", "idle");
                GameStats.battlesLost++;
            }
            ui.BattleArrows(null, null);
            yield return new WaitForSeconds(1.8f);
            ui.BattleShow(false);
            player.Anim.SetGroove(0); opp.SetGroove(0);
            player.Anim.Play("idle");
            ThirdPersonCamera.I.ClearFrame();
            Active = false;
            GameManager.I.RestoreMusic();
            done?.Invoke(won);
        }

        static readonly string[] Good = { "Bone-afide groove!", "Smooth like marrow!", "You've got skele-TONS of style!", "Spine-tingling!", "Humerus AND talented!" };
        static readonly string[] Bad = { "Wrong step! Your feet are SO fleshy.", "Oof. That move was a grave mistake.", "Nope! Even a zombie dances better.", "Wrong! I'm laughing my skull off!", "That's the wrong foot. And the wrong leg." };
        static string GoodQuip() => Good[UnityEngine.Random.Range(0, Good.Length)];
        static string WrongQuip() => Bad[UnityEngine.Random.Range(0, Bad.Length)];
    }
}
