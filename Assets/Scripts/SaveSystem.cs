using UnityEngine;

namespace GoldRaid
{
    // 存档（PlayerPrefs）。键统一 gr_ 前缀。
    public static class SaveSystem
    {
        public const string Key = "gr_save";
        public static float Money;
        public static int Kills, Ext, Deaths, Raids;
        public static string Weapon = "p92";
        public static string Armor = "none";
        public static int Meds = 3;
        public static int Ammo = 180;
        public static readonly string[] OwnedWeapons = new string[4];
        public static readonly string[] OwnedArmors = new string[3];

        public static void Load()
        {
            Money = PlayerPrefs.GetFloat("gr_money", 1800f);
            Kills = PlayerPrefs.GetInt("gr_kills");
            Ext = PlayerPrefs.GetInt("gr_ext");
            Deaths = PlayerPrefs.GetInt("gr_deaths");
            Raids = PlayerPrefs.GetInt("gr_raids");
            Weapon = PlayerPrefs.GetString("gr_wpn", "p92");
            Armor = PlayerPrefs.GetString("gr_arm", "none");
            Meds = PlayerPrefs.GetInt("gr_meds", 3);
            Ammo = PlayerPrefs.GetInt("gr_ammo", 180);
            OwnedWeapons[0] = "p92";
            OwnedWeapons[1] = PlayerPrefs.GetString("gr_own_ak", "");
            OwnedWeapons[2] = PlayerPrefs.GetString("gr_own_m4", "");
            OwnedWeapons[3] = PlayerPrefs.GetString("gr_own_mg", "");
            OwnedArmors[0] = "none";
            OwnedArmors[1] = PlayerPrefs.GetString("gr_own_lite", "");
            OwnedArmors[2] = PlayerPrefs.GetString("gr_own_heavy", "");
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat("gr_money", Money);
            PlayerPrefs.SetInt("gr_kills", Kills);
            PlayerPrefs.SetInt("gr_ext", Ext);
            PlayerPrefs.SetInt("gr_deaths", Deaths);
            PlayerPrefs.SetInt("gr_raids", Raids);
            PlayerPrefs.SetString("gr_wpn", Weapon);
            PlayerPrefs.SetString("gr_arm", Armor);
            PlayerPrefs.SetInt("gr_meds", Meds);
            PlayerPrefs.SetInt("gr_ammo", Ammo);
            PlayerPrefs.SetString("gr_own_ak", OwnedWeapons[1]);
            PlayerPrefs.SetString("gr_own_m4", OwnedWeapons[2]);
            PlayerPrefs.SetString("gr_own_mg", OwnedWeapons[3]);
            PlayerPrefs.SetString("gr_own_lite", OwnedArmors[1]);
            PlayerPrefs.SetString("gr_own_heavy", OwnedArmors[2]);
            PlayerPrefs.Save();
        }

        public static bool OwnsWeapon(string id)
        {
            foreach (var w in OwnedWeapons) if (w == id) return true;
            return false;
        }
        public static bool OwnsArmor(string id)
        {
            foreach (var a in OwnedArmors) if (a == id) return true;
            return false;
        }
        public static void BuyWeapon(string id, float price)
        {
            if (OwnsWeapon(id) || Money < price) return;
            Money -= price;
            for (int i = 1; i < 4; i++) if (GameData.Weapons[i].id == id) OwnedWeapons[i] = id;
            Save();
        }
        public static void BuyArmor(string id, float price)
        {
            if (OwnsArmor(id) || Money < price) return;
            Money -= price;
            for (int i = 1; i < 3; i++) if (GameData.Armors[i].id == id) OwnedArmors[i] = id;
            Save();
        }
        public static void ResetAll()
        {
            PlayerPrefs.DeleteAll();
            Load();
        }
    }
}
