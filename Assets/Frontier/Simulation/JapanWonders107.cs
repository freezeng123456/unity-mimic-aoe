using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frontier
{
    public partial class World
    {
        private const int InitialWonderCrewLimit = 4;

        public static bool IsAgeWonder(string id) => id == Toshogu || id == "golden_pavilion" ||
            id == "torii_gates" || id == "shogunate" || id == GreatBuddha || ChineseWonderBit(id)!=0 || IndianWonderBit(id)!=0;

        private static bool WonderCivilization(string id) => id is Japanese or Chinese or Indian;
        public bool UsesWonderAges(int player) => WonderCivilization(P(player)?.civilization);

        private bool UsedUniqueAgeWonder(int player, string id) => Players[player].civilization switch
        {
            Chinese => UsedChineseWonder(player, id),
            Indian => UsedIndianWonder(player, id),
            _ => false
        };

        public EntityState PendingAgeWonder(int player) => Entities.Find(entity => entity.owner == player &&
            entity.ageWonderAge > 0 && entity.Alive && !entity.Complete);

        private bool CanConstructWonder(EntityState worker, EntityDef definition) =>
            worker?.Worker == true && UsesWonderAges(worker.owner) && CanConstructDefinition(worker, definition);

        public string WonderPlacementReason(int player, EntityState town, string choiceId, Vector2 point)
        {
            string reason = WonderSiteReason(player, town, choiceId, ref point, out _, out var definition);
            if (reason != "") return reason;
            return Entities.Exists(worker => AvailableWonderBuilder(player, worker, definition))
                ? "" : "A free land villager is needed to start the wonder";
        }

        private string WonderSiteReason(int player, EntityState town, string choiceId, ref Vector2 point,
            out AgeChoiceDef choice, out EntityDef definition)
        {
            choice = null;
            definition = null;
            if (!UsesWonderAges(player)) return "This civilization uses town center age advancement";
            string reason = AgeReason(player, town);
            if (reason != "") return reason;
            choice = ResolveAgeChoice(player, Players[player].age + 1, choiceId);
            if (!IsAgeWonder(choice?.wonder)) return "Choose a wonder for the next age";
            if(UsedUniqueAgeWonder(player,choice.wonder))return "This wonder has already been completed";
            definition = Rules.Entity(choice.wonder);
            if (definition?.kind != EntityKind.Building) return "Wonder building is undefined";
            if (!SnapshotCodec.Finite(point)) return "Invalid wonder site";
            point = BuildPoint(player, definition.id, point);
            return CanBuild(player, definition.id, point, costCovered: true, ageWonder: true);
        }

        private bool AvailableWonderBuilder(int player, EntityState worker, EntityDef definition) =>
            worker.owner == player && CanConstructWonder(worker, definition) && !worker.hold &&
            (worker.orders.Count == 0 || worker.orders.Count == 1 && worker.orders.Peek().kind == OrderKind.Gather);

        private CommandResult StartAgeWonder(GameCommand command, EntityState town)
        {
            var point = command.point;
            string reason = WonderSiteReason(command.player, town, command.choice, ref point, out var choice, out var definition);
            if (reason != "") return CommandResult.Fail(reason);

            var crew = new List<EntityState>();
            if (command.actors.Length > 1)
            {
                for (int i = 1; i < command.actors.Length && crew.Count < InitialWonderCrewLimit; i++)
                {
                    var worker = Get(command.actors[i]);
                    if (worker?.owner == command.player && CanConstructWonder(worker, definition) && !crew.Contains(worker))
                        crew.Add(worker);
                }
            }
            else
            {
                crew = Entities.FindAll(worker => AvailableWonderBuilder(command.player, worker, definition));
                crew.Sort((left, right) =>
                {
                    int distance = (left.position - point).sqrMagnitude.CompareTo((right.position - point).sqrMagnitude);
                    return distance == 0 ? left.id.CompareTo(right.id) : distance;
                });
                if (crew.Count > InitialWonderCrewLimit) crew.RemoveRange(InitialWonderCrewLimit, crew.Count - InitialWonderCrewLimit);
            }
            if (crew.Count == 0) return CommandResult.Fail("A free land villager is needed to start the wonder");

            var age = Rules.Age(choice.age);
            Pay(command.player, age.cost, town.id, "Advance to age " + age.age);
            var foundation = Spawn(definition.id, command.player, point, false);
            foundation.ageWonderAge = age.age;
            foundation.ageWonderChoice = choice.id;
            foundation.paidConstruction = age.cost;
            foreach (var worker in crew)
            {
                worker.orders.Clear();
                InvalidateCommandPath(worker);
                worker.fireAt = -1;
                worker.attackTarget = 0;
                worker.hold = false;
                worker.orders.Enqueue(new UnitOrder(OrderKind.Build, point, foundation.id));
                worker.status = "Build";
            }
            Emit("AgeWonderFoundation", command.player, foundation.id, choice.id, age.age, town.id);
            return CommandResult.Ok("Constructing " + definition.name + " to reach age " + age.age);
        }

        private void CompleteAgeWonder(EntityState wonder)
        {
            var player = Players[wonder.owner];
            var choice = ResolveAgeChoice(player.id, wonder.ageWonderAge, wonder.ageWonderChoice);
            if (player.age + 1 != wonder.ageWonderAge || choice?.wonder != wonder.def.id)
                throw new InvalidOperationException("Invalid age wonder completion");
            CompleteAgeAdvancement(wonder, wonder.ageWonderAge, choice);
        }
    }
}
