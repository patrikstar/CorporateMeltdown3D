using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using CorporateMeltdown.Core;

namespace CorporateMeltdown.EditorTools
{
    // Часть IsoOfficeBuilder: планы офисов для доски в квартире. Координаты (x, z) совпадают со сценами.
    public static partial class IsoOfficeBuilder
    {
        private static PlanRoom PRoom(string name, float cx, float cz, float sx, float sz, Color color)
        {
            return new PlanRoom { name = name, center = new Vector2(cx, cz), size = new Vector2(sx, sz), color = color };
        }

        private static PlanMarker PMark(PlanMarkerKind kind, string label, float x, float z, string note)
        {
            return new PlanMarker { kind = kind, label = label, position = new Vector2(x, z), note = note };
        }

        private static PlanRoute PRoute(string label, Color color, bool closed, params float[] xz)
        {
            var r = new PlanRoute { label = label, color = color, closed = closed };
            for (int i = 0; i + 1 < xz.Length; i += 2) r.points.Add(new Vector2(xz[i], xz[i + 1]));
            return r;
        }

        private static OfficePlan GaragePlan()
        {
            OfficePlan p = EnsureAsset<OfficePlan>("Assets/_Project/Data/Plans", "Plan_garage");
            p.boundsMin = new Vector2(-12f, -8f);
            p.boundsMax = new Vector2(12f, 8f);
            p.rooms = new List<PlanRoom>
            {
                PRoom("OPEN SPACE", 0f, -3f, 24f, 10f, new Color(0.45f, 0.5f, 0.62f, 0.55f)),
                PRoom("BOSS OFFICE", -6f, 5f, 12f, 6f, new Color(0.55f, 0.38f, 0.65f, 0.55f)),
                PRoom("KITCHEN", 6f, 5f, 12f, 6f, new Color(0.7f, 0.58f, 0.38f, 0.55f))
            };
            p.markers = new List<PlanMarker>
            {
                PMark(PlanMarkerKind.Exit, "Exit", -10.8f, -4f,
                    "The front door on the left. Walk out once the stock is below $90."),
                PMark(PlanMarkerKind.Item, "Banana", 6f, 7.5f,
                    "On the kitchen counter. Place it on the boss's route; he falls when he steps on it."),
                PMark(PlanMarkerKind.Item, "Wet Floor sign", 10.2f, 3.2f,
                    "Next to the water cooler in the kitchen. Place it on a walkway to catch two people."),
                PMark(PlanMarkerKind.Item, "Super glue", GarageGlue.x, GarageGlue.z,
                    "On the cabinet by the front wall. Use it on the chair in the boss's office."),
                PMark(PlanMarkerKind.Item, "Air horn", GarageHorn.x, GarageHorn.z,
                    "On the cabinet by the front wall. Hide it under any free seat."),
                PMark(PlanMarkerKind.Target, "Printer", GaragePrinter.x, GaragePrinter.z,
                    "Tap it with no item selected: it covers the hallway with paper right on the boss's route.")
            };
            p.routes = new List<PlanRoute>
            {
                PRoute("Boss route", new Color(0.8f, 0.55f, 1f), false, -6f, 4.2f, -6f, 0.3f, 6f, 0.3f, 6f, 4.5f)
            };
            EditorUtility.SetDirty(p);
            return p;
        }

        private static OfficePlan AcmePlan()
        {
            OfficePlan p = EnsureAsset<OfficePlan>("Assets/_Project/Data/Plans", "Plan_acme");
            p.boundsMin = new Vector2(-20f, -14f);
            p.boundsMax = new Vector2(20f, 14f);
            p.rooms = new List<PlanRoom>
            {
                PRoom("BOSS", -14f, 9f, 12f, 10f, new Color(0.55f, 0.38f, 0.65f, 0.55f)),
                PRoom("CONFERENCE", -2f, 9f, 12f, 10f, new Color(0.4f, 0.5f, 0.65f, 0.55f)),
                PRoom("KITCHEN", 9f, 9f, 10f, 10f, new Color(0.7f, 0.58f, 0.38f, 0.55f)),
                PRoom("STORAGE", 17f, 9f, 6f, 10f, new Color(0.5f, 0.52f, 0.5f, 0.55f)),
                PRoom("OPEN SPACE", 0f, -2f, 40f, 12f, new Color(0.45f, 0.5f, 0.62f, 0.45f)),
                PRoom("LOBBY", -14f, -11f, 12f, 6f, new Color(0.65f, 0.52f, 0.42f, 0.55f)),
                PRoom("WC M", -6f, -11f, 4f, 6f, new Color(0.4f, 0.55f, 0.6f, 0.55f)),
                PRoom("WC W", -2f, -11f, 4f, 6f, new Color(0.7f, 0.5f, 0.6f, 0.55f)),
                PRoom("ANNEX / IT", 10f, -11f, 20f, 6f, new Color(0.45f, 0.58f, 0.5f, 0.55f))
            };
            p.markers = new List<PlanMarker>
            {
                PMark(PlanMarkerKind.Exit, "Main entrance", -19f, -11f,
                    "The exit. Reach it after the stock drops below $90. During a fire alarm everyone runs here."),
                PMark(PlanMarkerKind.Item, "Banana", 9f, 13.3f,
                    "On the kitchen counter. Place it on the boss's route; he falls when he steps on it."),
                PMark(PlanMarkerKind.Item, "Wet Floor sign", 18.5f, 6.5f,
                    "In the storage room next to the trolley. Place it on a walkway to catch two people."),
                PMark(PlanMarkerKind.Item, "Salt shaker", 11.4f, 7.6f,
                    "On the kitchen table. Use it on the coffee machine."),
                PMark(PlanMarkerKind.Target, "Coffee machine", 6.4f, 13.3f,
                    "Select the salt shaker and tap the machine. The first person to drink from it spits it out and falls."),
                PMark(PlanMarkerKind.Target, "Server rack", 19.3f, -13.3f,
                    "In the annex. Tap it with no item selected: workers panic and the boss goes to check."),
                PMark(PlanMarkerKind.Target, "Fire alarm", 19.5f, 0.5f,
                    "The red button on the right wall. Everyone runs to the exit, but security comes to the button."),
                PMark(PlanMarkerKind.Item, "Meme drive", OfficeMemeDrive.x, OfficeMemeDrive.z,
                    "On the cabinet in the annex. Use it on the laptop in the conference room."),
                PMark(PlanMarkerKind.Item, "Laxative", OfficeLaxative.x, OfficeLaxative.z,
                    "On the printer table in the storage room. Use it on the water cooler in the kitchen."),
                PMark(PlanMarkerKind.Item, "Super glue", OfficeGlue.x, OfficeGlue.z,
                    "On the sideboard in the conference room. Use it on the chair in the boss's office."),
                PMark(PlanMarkerKind.Item, "Air horn", OfficeHorn.x, OfficeHorn.z,
                    "On the filing cabinets in the annex. Hide it under any free seat."),
                PMark(PlanMarkerKind.Target, "PA microphone", OfficeMicrophone.x, OfficeMicrophone.z,
                    "On the reception desk. Tap it with no item selected and choose where to send security."),
                PMark(PlanMarkerKind.Target, "Meeting laptop", OfficeLaptop.x, OfficeLaptop.z,
                    "Plug in the meme drive before a board meeting or an investor presentation."),
                PMark(PlanMarkerKind.Target, "Printer", OfficePrinter.x, OfficePrinter.z,
                    "Tap it with no item selected: people slip on the paper, and security comes to the noise."),
                PMark(PlanMarkerKind.Watch, "Security post", -18.2f, -4.2f,
                    "The guard stands here until your first prank, then starts patrolling the open space."),
                PMark(PlanMarkerKind.Watch, "Reception", -12f, -10.5f,
                    "The secretary watches the lobby and stops anyone sneaking past the desk.")
            };
            p.routes = new List<PlanRoute>
            {
                PRoute("Guard patrol (after a prank)", new Color(1f, 0.4f, 0.4f), true, -17f, 2.5f, 17.5f, 2.5f, 17.5f, -2.8f, -17f, -2.8f),
                PRoute("Boss route", new Color(0.8f, 0.55f, 1f), false, -14f, 7f, -11f, 2.5f, 9.5f, 2.5f, 6.6f, 12.2f)
            };
            EditorUtility.SetDirty(p);
            return p;
        }
    }
}
