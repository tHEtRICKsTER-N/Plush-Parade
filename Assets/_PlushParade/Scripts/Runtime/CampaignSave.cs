using UnityEngine;

namespace PlushParade
{
    /// <summary>Stores the opening puzzle, not individual moves. Stage 4 marks the end of a three-level run.</summary>
    public static class CampaignSave
    {
        const string Stage="Parade.Stage", Layout="Parade.Seed";
        public static int Seed => PlayerPrefs.GetInt(Layout,0);
        public static int Level => Seed>0 ? Mathf.Clamp(PlayerPrefs.GetInt(Stage,1),1,3) : 1;
        public static bool Finished => Seed>0 && PlayerPrefs.GetInt(Stage)==4;
        public static bool Completed => PlayerPrefs.GetInt("Parade.Completed")==1;

        public static void Begin(int seed) => Write(1,seed);

        public static void Win(int level,int seed)
        {
            if (seed!=Seed || level!=Level || Finished) return;
            if (level==3) PlayerPrefs.SetInt("Parade.Completed",1);
            Write(level+1,seed);
        }

        static void Write(int stage,int seed)
        {
            PlayerPrefs.SetInt(Layout,seed);
            PlayerPrefs.SetInt(Stage,stage);
            PlayerPrefs.Save();
        }
    }
}
