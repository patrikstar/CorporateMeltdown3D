using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.Gameplay
{
    /// <summary>
    /// Applies the selected costume to the player's model: repaints the parts and turns on the accessories.
    /// </summary>
    public class PlayerCostume : MonoBehaviour
    {
        private readonly Material[] mats = new Material[4];
        private CostumePart[] parts;
        private Transform cap, tie, glasses, wig, quiff;

        private void Awake()
        {
            parts = GetComponentsInChildren<CostumePart>(true);
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                switch (t.name)
                {
                    case "Cap": cap = t; break;
                    case "Tie": tie = t; break;
                    case "Glasses": glasses = t; break;
                    case "Wig": wig = t; break;
                    case "Quiff": quiff = t; break;
                }
            }

            // Own materials, so that the shared NPC materials are not repainted.
            foreach (CostumePart p in parts)
            {
                int r = (int)p.Role;
                Renderer rend = p.GetComponent<Renderer>();
                if (rend == null) continue;
                if (mats[r] == null) mats[r] = new Material(rend.sharedMaterial);
                rend.sharedMaterial = mats[r];
            }
        }

        private void OnEnable()
        {
            Costumes.Changed += Apply;
            Apply();
        }

        private void Start()
        {
            // In a company level, say once who the player is taken for here.
            if (GameManager.Instance != null && Disguise.Current != Standing.Neutral)
                PlayerController.Notify(Disguise.Describe(Costumes.All[Costumes.Selected], GameSession.Current));
        }

        private void OnDisable()
        {
            Costumes.Changed -= Apply;
        }

        private void OnDestroy()
        {
            foreach (Material m in mats)
                if (m != null) Destroy(m);
        }

        private static void Tint(Material m, Color c)
        {
            if (m == null) return;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        }

        public void Apply()
        {
            if (parts == null) return;
            Disguise.Refresh();
            CostumeDef d = Costumes.All[Costumes.Selected];

            Tint(mats[(int)CostumeRole.Shirt], d.shirt);
            Tint(mats[(int)CostumeRole.Pants], d.pants);
            Tint(mats[(int)CostumeRole.Hair], d.hair);
            Tint(mats[(int)CostumeRole.Accent], d.accent);

            if (cap != null) cap.gameObject.SetActive(d.cap);
            if (tie != null) tie.gameObject.SetActive(d.tie);
            if (glasses != null) glasses.gameObject.SetActive(d.glasses);
            if (wig != null) wig.gameObject.SetActive(d.wig);
            if (quiff != null) quiff.gameObject.SetActive(!d.cap && !d.wig);
        }
    }
}
