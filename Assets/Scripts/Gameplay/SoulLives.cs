using UnityEngine;
using UnityEngine.SceneManagement;

namespace SacredDrum.Gameplay
{
    public static class SoulLives
    {
        public const int StartingLives = 3;
        public const int Maximum = 10;
        public const int ShardsPerLife = 5;
        public static int Lives { get; private set; } = StartingLives;
        public static int Shards { get; private set; }
        public static bool GameOver { get; private set; }
        private static int entryShards;
        private static DrumFragmentId entryFragments;
        private static bool restarting;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Reset()
        {
            Lives = StartingLives;
            Shards = entryShards = 0;
            entryFragments = DrumFragmentId.None;
            GameOver = restarting = false;
        }

        internal static void Restore(int lives, int shards)
        {
            Lives = lives;
            Shards = shards;
        }

        internal static void BeginScene()
        {
            CampaignRun.BeginMap();
            GameOver = false;
            entryShards = Shards;
            entryFragments = DrumFragments.Collected;
            restarting = false;
        }

        internal static void LoseLife()
        {
            if (Lives == 0) return;
            Lives--;
            CampaignRun.Current.deaths++;
        }

        // Called after the defeat animation, before any checkpoint restoration.
        internal static bool CanRespawn(MonoBehaviour owner)
        {
            if (Lives > 0) return true;
            GameOver = true;
            GameplayFlow.Read(owner, true);
            return false;
        }

        internal static void Restart()
        {
            if (!GameOver || restarting) return;
            restarting = true;
            CampaignRun.Retry();
            Lives = StartingLives;
            Shards = entryShards;
            DrumFragments.Reset();
            DrumFragments.Record(entryFragments);
            SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().path);
        }

        internal static bool Collect(bool whole)
        {
            if (Lives == 0 || Lives >= Maximum || GameOver) return false;
            if (whole) Lives++;
            else if (++Shards == ShardsPerLife)
            {
                Shards = 0;
                Lives++;
            }
            return true;
        }
    }
}
