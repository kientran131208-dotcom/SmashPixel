#if UNITY_EDITOR
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Random = UnityEngine.Random;

namespace SmashPixel.Tests
{
    public sealed class BotSelfPlayTests
    {
        [UnityTest, Timeout(900000)]
        public IEnumerator UtilityMirrorSeries()
        {
            string path = Environment.GetEnvironmentVariable("SMASHPIXEL_SELF_PLAY_CSV");
            if (string.IsNullOrWhiteSpace(path)) Assert.Ignore("Set SMASHPIXEL_SELF_PLAY_CSV to run the balance benchmark.");
            int pairCount = ReadInt("SMASHPIXEL_SELF_PLAY_PAIRS", 12);
            int firstSeed = ReadInt("SMASHPIXEL_SELF_PLAY_SEED", 1200);
            float maxDelta = Time.maximumDeltaTime;
            float originalCapture = Time.captureDeltaTime;
            float timeScale = Time.timeScale;
            int originalVSync = QualitySettings.vSyncCount;
            int originalFrameRate = Application.targetFrameRate;
            var randomState = Random.state;

            try
            {
                Time.timeScale = 1;
                Time.captureDeltaTime = Time.fixedDeltaTime;
                Time.maximumDeltaTime = Time.fixedDeltaTime;
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;

                EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/MainMenu.unity",
                    new LoadSceneParameters(LoadSceneMode.Single));
                yield return null;
                yield return null;

                var menu = BattleMenu.Active;
                Assert.IsNotNull(menu);
                var round = menu.GetComponent<RoundController>();
                var floor = GameObject.Find("StageCollision").GetComponent<Collider2D>();
                var fighters = UnityEngine.Object.FindObjectsByType<FighterCombat>(FindObjectsSortMode.None)
                    .OrderBy(fighter => fighter.PlayerIndex).ToArray();
                Assert.AreEqual(2, fighters.Length);
                var standingSizes = new Vector2[2];
                var standingOffsets = new Vector2[2];
                foreach (var fighter in fighters)
                {
                    var capsule = fighter.GetComponent<CapsuleCollider2D>();
                    standingSizes[fighter.CharacterIndex] = capsule.size;
                    standingOffsets[fighter.CharacterIndex] = capsule.offset;
                }
                foreach (var camera in Camera.allCameras) camera.enabled = false;

                var modes = menu.GetComponent<AIMatchModes>();
                var originalBrain = modes.Utility;
                var overlay = menu.GetComponent<BotDebugOverlay>();
                if (overlay != null) overlay.enabled = false;
                var brains = new UtilityFighterAI[2];

                using var csv = new StreamWriter(path);
                csv.WriteLine("seed,mario_slot,gap,offset,winner,end,seconds,mario_stocks,link_stocks,mario_damage_taken,link_damage_taken,mario_spins,link_grabs");
                for (int pair = 0; pair < pairCount; pair++)
                {
                    int seed = firstSeed + pair;
                    var opening = new System.Random(seed);
                    float gap = pair % 3 == 0 ? 2.5f : pair % 3 == 1 ? 4.5f : 6.5f;
                    float offset = (float)(opening.NextDouble() * 3 - 1.5);
                    for (int marioSlot = 0; marioSlot < 2; marioSlot++)
                    {
                        menu.OpenSelection();
                        menu.SelectMode(OpponentMode.Local);
                        menu.SelectInfiniteTime(false);
                        menu.SelectCharacter(marioSlot, 0);
                        menu.SelectCharacter(1 - marioSlot, 1);
                        Random.InitState(seed);
                        Assert.IsTrue(menu.StartBattle());
                        originalBrain.enabled = false;
                        for (int slot = 0; slot < 2; slot++)
                        {
                            var fighter = fighters[slot];
                            Assert.AreEqual(slot == marioSlot ? 0 : 1, fighter.CharacterIndex);
                            var capsule = fighter.GetComponent<CapsuleCollider2D>();
                            Assert.AreEqual(standingSizes[fighter.CharacterIndex], capsule.size, "Hurtbox must follow the selected fighter.");
                            Assert.AreEqual(standingOffsets[fighter.CharacterIndex], capsule.offset);
                            var body = fighter.GetComponent<Rigidbody2D>();
                            float mirror = marioSlot == 0 ? 1 : -1;
                            body.position = new Vector2(floor.bounds.center.x + offset * mirror +
                                (slot == 0 ? -gap / 2 : gap / 2), body.position.y);
                            fighter.GetComponent<KeyboardFighterInput>().enabled = false;
                            fighter.ExternalControl = true;
                            fighter.GetComponent<FighterDefense>().ExternalControl = true;
                            if (brains[slot] != null)
                            {
                                brains[slot].enabled = false;
                                UnityEngine.Object.Destroy(brains[slot]);
                            }
                            var brain = fighter.gameObject.AddComponent<UtilityFighterAI>();
                            brain.Configure(fighters[1 - slot], floor);
                            fighter.GetComponent<FighterMotor>().SetInputSource(fighter.GetComponent<FighterAgentControl>());
                            brains[slot] = brain;
                        }
                        Physics2D.SyncTransforms();

                        var mario = fighters[marioSlot];
                        var link = fighters[1 - marioSlot];
                        float marioDamage = 0, linkDamage = 0;
                        void MarioHit(float damage) => marioDamage += damage;
                        void LinkHit(float damage) => linkDamage += damage;
                        mario.DamageTaken += MarioHit;
                        link.DamageTaken += LinkHit;
                        float start = Time.time;
                        int spins = 0, grabs = 0;
                        MarioMove previousMario = MarioMove.None;
                        LinkMove previousLink = LinkMove.None;
                        while (!round.Finished && Time.time - start < 184)
                        {
                            var marioMove = mario.MarioSkills.Current;
                            var linkMove = link.LinkSkills.Current;
                            if (marioMove == MarioMove.StarSpin && previousMario != marioMove) spins++;
                            if (linkMove == LinkMove.Grab && previousLink != linkMove) grabs++;
                            previousMario = marioMove;
                            previousLink = linkMove;
                            yield return null;
                        }
                        mario.DamageTaken -= MarioHit;
                        link.DamageTaken -= LinkHit;
                        Assert.IsTrue(round.Finished, "Match timer or KO should end every match.");
                        string winner = round.Winner < 0 ? "Draw" : round.Winner == marioSlot ? "Mario" : "Link";
                        string end = round.Remaining > 0 ? "stocks" : "timer";
                        string row = FormattableString.Invariant($"{seed},{marioSlot + 1},{gap:F2},{offset * (marioSlot == 0 ? 1 : -1):F2},{winner},{end},{Time.time - start:F2},{round.Stocks(marioSlot)},{round.Stocks(1 - marioSlot)},{marioDamage:F2},{linkDamage:F2},{spins},{grabs}");
                        csv.WriteLine(row);
                        csv.Flush();
                        Debug.Log("SELF_PLAY " + row);
                    }
                }
                foreach (var brain in brains) brain.enabled = false;
                menu.OpenSelection();
            }
            finally
            {
                Time.captureDeltaTime = originalCapture;
                Time.maximumDeltaTime = maxDelta;
                Time.timeScale = timeScale;
                QualitySettings.vSyncCount = originalVSync;
                Application.targetFrameRate = originalFrameRate;
                Random.state = randomState;
            }
        }

        private static int ReadInt(string name, int fallback) =>
            int.TryParse(Environment.GetEnvironmentVariable(name), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
                ? Mathf.Max(1, parsed)
                : fallback;
    }
}
#endif
