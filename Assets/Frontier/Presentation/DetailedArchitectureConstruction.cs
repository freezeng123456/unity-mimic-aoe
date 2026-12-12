using UnityEngine;
using S=Frontier.ArchitecturalMaterials.Surface;

namespace Frontier
{
    public static partial class DetailedArchitecture
    {
        sealed partial class Builder
        {
            ArchitecturalGeometry constructionTimber, constructionShell;
            Material constructionWood;

            bool PhasedFrenchConstruction => FrenchProduction || french && entity.def.id is "house" or "town";
            bool PhasedConstruction => RegionalSeat || PhasedFrenchConstruction || OttomanSettlementBuilding || BritishSettlementBuilding ||
                DutchSettlementBuilding || MaltaSettlementBuilding || ItalianSettlementBuilding || AztecSettlementBuilding ||
                HaudSettlementBuilding || IncaSettlementBuilding || AmericanArmoryBuilding || MexicanHaciendaBuilding || entity.def.id==World.DanishCustomsHouse;

            void EnsureConstructionGeometry()
            {
                constructionTimber ??= new ArchitecturalGeometry();
                constructionShell ??= new ArchitecturalGeometry();
                constructionWood ??= BuildingMaterial(S.Wood, new Color(.62f, .45f, .29f));
            }

            void AddHallConstruction(Vector3 origin, float halfWidth, float halfDepth, float wallHeight,
                float roofRise, bool openFront = false, bool crosswiseRidge = false)
            {
                EnsureConstructionGeometry();

                const float sill = .23f;
                float eave = sill + wallHeight;
                Vector3 P(float x, float y, float z) => origin + new Vector3(x, y, z);
                void Timber(Vector3 a, Vector3 b, float thickness) =>
                    constructionTimber.Beam(a, b, thickness, thickness, constructionWood);

                // These are the same wall and eave lines as the finished hall.
                foreach (int side in new[] { -1, 1 })
                {
                    float x = side * halfWidth;
                    float z = side * halfDepth;
                    Timber(P(x, sill, -halfDepth), P(x, eave, -halfDepth), .15f);
                    Timber(P(x, sill, halfDepth), P(x, eave, halfDepth), .15f);
                    Timber(P(x, eave, -halfDepth), P(x, eave, halfDepth), .16f);
                    Timber(P(-halfWidth, eave, z), P(halfWidth, eave, z), .16f);
                    Timber(P(x, sill + wallHeight * .52f, -halfDepth), P(x, eave, -halfDepth * .29f), .11f);
                    Timber(P(side * halfWidth * .27f, sill, -halfDepth),
                        P(side * halfWidth * .27f, eave, -halfDepth), .12f);
                }
                Timber(P(0, sill, halfDepth), P(0, eave, halfDepth), .13f);

                // Build the lower courses before closing the walls. The front
                // retains an entry bay and a lower unfinished section.
                Vector3 wallBase = origin + Vector3.up * sill;
                MasonryCourses(wallBase + Vector3.forward * halfDepth, halfWidth * 1.87f, wallHeight * .55f, true);
                MasonryCourses(wallBase + Vector3.left * halfWidth, halfDepth * 1.83f, wallHeight * .49f, false);
                MasonryCourses(wallBase + Vector3.right * halfWidth, halfDepth * 1.83f, wallHeight * .38f, false);
                if (!openFront)
                {
                    MasonryCourses(P(-halfWidth * .64f, sill, -halfDepth), halfWidth * .65f, wallHeight * .43f, true);
                    MasonryCourses(P(halfWidth * .64f, sill, -halfDepth), halfWidth * .65f, wallHeight * .31f, true);
                }

                if (crosswiseRidge)
                {
                    foreach (float section in new[] { -.90f, 0f, .90f })
                    {
                        float x = halfWidth * section;
                        var ridge = P(x, eave + roofRise, 0);
                        constructionShell.Beam(P(x, eave, -halfDepth), P(x, eave, halfDepth), .13f, .13f, constructionWood);
                        constructionShell.Beam(P(x, eave, -halfDepth), ridge, .12f, .12f, constructionWood);
                        constructionShell.Beam(P(x, eave, halfDepth), ridge, .12f, .12f, constructionWood);
                    }
                    constructionShell.Beam(P(-halfWidth, eave + roofRise, 0), P(halfWidth, eave + roofRise, 0),
                        .15f, .15f, constructionWood);
                    return;
                }

                foreach (float section in new[] { -.91f, 0f, .91f })
                {
                    float z = halfDepth * section;
                    constructionShell.Beam(P(-halfWidth, eave, z), P(halfWidth, eave, z), .13f, .13f, constructionWood);
                    if (roofRise <= 0) continue;
                    foreach (int side in new[] { -1, 1 })
                    {
                        if (ottoman)
                        {
                            constructionShell.Beam(P(side * halfWidth, eave, z), P(0, eave + roofRise, z * .46f),
                                .12f, .12f, constructionWood);
                            continue;
                        }
                        var knee = P(side * halfWidth * .65f, eave + roofRise * .73f, z * .68f);
                        constructionShell.Beam(P(side * halfWidth, eave, z), knee, .12f, .12f, constructionWood);
                        constructionShell.Beam(knee, P(0, eave + roofRise, z * .36f), .12f, .12f, constructionWood);
                    }
                }
                if (roofRise <= 0) return;
                float ridgeHalfLength = halfDepth * (ottoman ? .46f : .36f);
                constructionShell.Beam(P(0, eave + roofRise, -ridgeHalfLength),
                    P(0, eave + roofRise, ridgeHalfLength), .15f, .15f, constructionWood);
                if (ottoman) return;
                foreach (int side in new[] { -1, 1 })
                    constructionShell.Beam(P(side * halfWidth * .65f, eave + roofRise * .73f, -halfDepth * .68f),
                        P(side * halfWidth * .65f, eave + roofRise * .73f, halfDepth * .68f), .11f, .11f, constructionWood);
            }

            void MasonryCourses(Vector3 foot, float length, float height, bool alongX)
            {
                const int courses = 3;
                float courseHeight = height / courses;
                Vector3 axis = alongX ? Vector3.right : Vector3.forward;
                for (int course = 0; course < courses; course++)
                {
                    float span = length * (1f - course * .10f);
                    float thickness = .22f - course * .025f;
                    Vector3 size = alongX ? new Vector3(span, courseHeight - .012f, thickness)
                        : new Vector3(thickness, courseHeight - .012f, span);
                    Vector3 center = foot + Vector3.up * ((course + .5f) * courseHeight) - axis * ((length - span) * .5f);
                    constructionShell.Box(center, size, course == 2 ? trim : stone);
                }
            }

            void CreateConstructionStages(ArchitectureModel model)
            {
                // Shared ground dressing stays on the actual foundation.
                // Timber and loose materials are removed when construction ends.
                var site = new ArchitecturalGeometry();
                for (int layer = 0; layer < 2; layer++)
                    for (int piece = 0; piece < 3 - layer; piece++)
                        site.Box(new Vector3(w * .51f, .28f + layer * .10f, d * -.70f + piece * .13f),
                            new Vector3(Mathf.Min(w * .68f, 1.65f), .10f, .12f), constructionWood);
                for (int piece = 0; piece < 3; piece++)
                    site.Box(new Vector3(w * -.62f + piece * .25f, .31f, d * -.69f + piece % 2 * .13f),
                        new Vector3(.22f, .15f, .26f), piece == 2 ? trim : stone, Quaternion.Euler(0, piece * 14f, 0));

                model.Scaffold = site.Create(root, "Construction materials");
                model.TimberFrame = constructionTimber.Create(model.Scaffold, "Raised timber frame");
                model.PartialShell = constructionShell.Create(model.Scaffold, "Open masonry and roof trusses");
                model.FinishingScaffold = FinishingScaffold(model.Scaffold);
            }

            Transform FinishingScaffold(Transform parent)
            {
                var platform = new ArchitecturalGeometry();
                float x = -w * 1.01f, near = -d * .79f, far = d * .10f;
                const float deck = 1.30f;
                foreach (float z in new[] { near, far })
                    platform.Beam(new Vector3(x, .19f, z), new Vector3(x, deck + .63f, z), .13f, .13f, constructionWood);
                platform.Beam(new Vector3(x, .27f, near), new Vector3(x, deck, far), .095f, .095f, constructionWood);
                platform.Beam(new Vector3(x, deck + .55f, near), new Vector3(x, deck + .55f, far), .10f, .10f, constructionWood);
                platform.Box(new Vector3(x + .18f, deck, (near + far) * .5f),
                    new Vector3(.52f, .13f, far - near + .16f), constructionWood);

                float ladderX = x + .15f;
                foreach (int side in new[] { -1, 1 })
                    platform.Beam(new Vector3(ladderX + side * .14f, .20f, near - .32f),
                        new Vector3(ladderX + side * .14f, deck + .16f, near), .06f, .06f, constructionWood);
                for (int rung = 1; rung < 6; rung++)
                {
                    float fraction = rung / 6f;
                    float y = Mathf.Lerp(.20f, deck + .16f, fraction);
                    float z = Mathf.Lerp(near - .32f, near, fraction);
                    platform.Beam(new Vector3(ladderX - .14f, y, z), new Vector3(ladderX + .14f, y, z), .06f, .06f, constructionWood);
                }
                return platform.Create(parent, "Roof finishing scaffold and ladder");
            }
        }
    }
}
