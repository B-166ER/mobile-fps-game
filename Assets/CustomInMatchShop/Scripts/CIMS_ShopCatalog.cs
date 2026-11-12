using System;
using System.Collections.Generic;
using UnityEngine;

namespace CustomInMatchShop
{
    [Serializable]
    public class CIMS_CatalogEntry
    {
        [GunID] public int gunId;
        public int price;
        public CIMS_ShopCategory category;
        public Sprite iconOverride;
        [Tooltip("Max bought copies of this grenade type (spawn freebie does not count).")]
        public int maxCarry = 1;
    }

    [CreateAssetMenu(fileName = "CIMS_ShopCatalog", menuName = "Custom In-Match Shop/Catalog")]
    public class CIMS_ShopCatalog : ScriptableObject
    {
        public List<CIMS_CatalogEntry> entries = new();
    }
}
