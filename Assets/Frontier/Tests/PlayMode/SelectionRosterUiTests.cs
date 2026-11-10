using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Frontier.Tests
{
    // Exercise the production InputSystem -> native pointer -> UGUI path.
    public sealed class SelectionRosterUiTests : NativeInputFixture
    {
        private Transform Roster=>session.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Selection roster");
        private Transform SelectionCard=>session.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Selected object");
        private Button[] Groups()=>Roster.GetComponentsInChildren<Button>().Where(b=>b.name.StartsWith("Selection group · ")).ToArray();
        private Button Group(EntityState entity)=>Groups().Single(b=>b.name=="Selection group · "+entity.def.name+" · owner "+entity.owner);
        private static int Count(Button group)=>int.Parse(group.GetComponentsInChildren<Text>().Single(t=>t.enabled).text);
        private int Commands()=>game.Recorder.Capture().records.Count(r=>r.kind==ReplayOperation.Command);
        private void Select(params EntityState[] entities)
        {game.Controls.Select(null);foreach(var entity in entities)game.Controls.Select(entity,true);}
        private void Down(Vector2 point)=>InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Left));
        private void Up(Vector2 point)=>InputSystem.QueueStateEvent(mouse,new MouseState{position=point});
        private void AssertHealth(params EntityState[] entities)
        {
            string total=$"HP {entities.Sum(e=>e.hp):0} / {entities.Sum(e=>game.World.MaxHp(e)):0}";
            Assert.IsTrue(SelectionCard.GetComponentsInChildren<Text>().Any(t=>t.enabled&&t.text==total),"Selected health must total all remaining entities");
        }

        [UnityTest] public IEnumerator MixedTypeClickKeepsOnlySelectedMembersAndIssuesNoWorldCommand()
        {
            var first=SpawnHere("musketeer",0,site);var second=SpawnHere("musketeer",0,site+Vector2.right);
            var archer=SpawnHere("longbow",0,site+Vector2.right*2);var outside=SpawnHere("musketeer",0,site+Vector2.right*3);
            first.hp*=.5f;archer.hp*=.75f;Select(first,archer,second);yield return Ready();
            Assert.AreEqual(2,Groups().Length);Assert.AreEqual(2,Count(Group(first)));Assert.AreEqual(1,Count(Group(archer)));
            Assert.IsTrue(SelectionCard.GetComponentsInChildren<Text>().Any(t=>t.text=="3 SELECTED"));AssertHealth(first,archer,second);
            yield return Press(Key.A);Assert.IsTrue(game.Controls.AttackMode);
            int before=Commands();yield return Click(ButtonCenter(Group(first)));yield return Ready();
            CollectionAssert.AreEqual(new[]{first.id,second.id},game.Controls.Selected);
            Assert.IsFalse(game.Controls.Selected.Contains(outside.id),"A roster click cannot expand selection to other world units");
            Assert.AreEqual(before,Commands(),"The roster gesture must not leak through into attack-move targeting");
            Assert.IsFalse(game.Controls.AttackMode);
            foreach(var entity in new[]{first,second,archer,outside})Assert.IsEmpty(entity.orders);
            AssertHealth(first,second);
        }

        [UnityTest] public IEnumerator ShiftRemovalCanShrinkToOneUnitThenClearTheFinalSurvivor()
        {
            var first=SpawnHere("musketeer",0);var second=SpawnHere("musketeer",0,site+Vector2.right);
            var survivor=SpawnHere("longbow",0,site+Vector2.right*2);Select(first,second,survivor);yield return Ready();
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftShift));yield return Ready();
            int before=Commands();yield return Click(ButtonCenter(Group(first)));yield return Ready();
            CollectionAssert.AreEqual(new[]{survivor.id},game.Controls.Selected);Assert.AreEqual(1,Groups().Length);AssertHealth(survivor);
            yield return Click(ButtonCenter(Group(survivor)));yield return Ready();
            Assert.IsEmpty(game.Controls.Selected);Assert.IsNull(game.Controls.FirstSelected);
            Assert.IsFalse(Roster.gameObject.activeInHierarchy);Assert.IsFalse(SelectionCard.gameObject.activeInHierarchy);
            Assert.AreEqual(before,Commands());
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Ready();
        }

        [UnityTest] public IEnumerator SameDefinitionWithDifferentOwnersHasSeparateCountsAndFilters()
        {
            var friendly=SpawnHere("musketeer",0);var another=SpawnHere("musketeer",0,site+Vector2.right);
            var enemy=SpawnHere("musketeer",1,site+Vector2.right*2);Select(friendly,enemy,another);yield return Ready();
            Assert.AreEqual(2,Groups().Length,"Ownership is part of each roster group identity");
            Assert.AreEqual(2,Count(Group(friendly)));Assert.AreEqual(1,Count(Group(enemy)));AssertHealth(friendly,enemy,another);
            int before=Commands();yield return Click(ButtonCenter(Group(enemy)));yield return Ready();
            CollectionAssert.AreEqual(new[]{enemy.id},game.Controls.Selected);Assert.AreEqual(before,Commands());
        }

        [UnityTest] public IEnumerator SelectedDeathRefreshesGroupCountHealthAndSubsequentPointerFiltering()
        {
            var fallen=SpawnHere("musketeer",0);var survivor=SpawnHere("musketeer",0,site+Vector2.right);
            var archer=SpawnHere("longbow",0,site+Vector2.right*2);Select(fallen,survivor,archer);yield return Ready();
            game.World.ApplyDamage(fallen,100000,DamageKind.Siege,1);yield return Ready();
            CollectionAssert.AreEqual(new[]{survivor.id,archer.id},game.Controls.Selected);
            Assert.AreEqual(2,Groups().Length);Assert.AreEqual(1,Count(Group(survivor)));AssertHealth(survivor,archer);
            int before=Commands();yield return Click(ButtonCenter(Group(survivor)));yield return Ready();
            CollectionAssert.AreEqual(new[]{survivor.id},game.Controls.Selected);Assert.AreEqual(before,Commands());
            game.World.ApplyDamage(survivor,100000,DamageKind.Siege,1);yield return Ready();
            Assert.IsEmpty(game.Controls.Selected);Assert.IsFalse(SelectionCard.gameObject.activeInHierarchy);
        }

        [UnityTest] public IEnumerator FogLossRemovesEnemyGroupAndRestoresSingleUnitDetails()
        {
            var friendly=SpawnHere("musketeer",0);var enemy=SpawnHere("longbow",1,site+Vector2.right);
            Select(friendly,enemy);yield return Ready();Assert.AreEqual(2,Groups().Length);
            game.World.Fog.RestoreState(new int[game.World.Fog.CaptureState().Length]);yield return Ready();
            CollectionAssert.AreEqual(new[]{friendly.id},game.Controls.Selected);AssertHealth(friendly);
            Assert.IsFalse(Roster.gameObject.activeInHierarchy);
        }

        [UnityTest] public IEnumerator HeldGroupPressCannotFilterTheNewOccupantAfterLeaderDeath()
        {
            var fallen=SpawnHere("musketeer",0);var archer=SpawnHere("longbow",0,site+Vector2.right);
            var pike=SpawnHere("pike",0,site+Vector2.right*2);Select(fallen,archer,pike);yield return Ready();
            var pressed=Group(fallen);var point=ButtonCenter(pressed);int before=Commands();
            Down(point);yield return Ready();game.World.ApplyDamage(fallen,100000,DamageKind.Siege,1);yield return Ready();
            Assert.AreSame(pressed,Group(archer),"The persistent slot now displays a different group");
            Assert.Less(Vector2.Distance(point,ButtonCenter(Group(archer))),.01f);
            Up(point);yield return Ready();yield return Ready();
            CollectionAssert.AreEqual(new[]{archer.id,pike.id},game.Controls.Selected,"An old press must not filter the replacement group");
            Assert.AreEqual(before,Commands());
        }

        [UnityTest] public IEnumerator SeventhGroupUsesPagingAndCanBeSelectedWithoutExpandingTheRoster()
        {
            var definitions=game.Rules.entities.Where(e=>e.kind==EntityKind.Unit&&!e.waterborne).Take(7).ToArray();
            Assert.AreEqual(7,definitions.Length);
            var entities=definitions.Select((definition,index)=>SpawnHere(definition.id,0,site+Vector2.right*index)).ToArray();
            Select(entities);yield return Ready();Assert.AreEqual(6,Groups().Length);
            var next=Roster.GetComponentsInChildren<Button>().Single(b=>b.name==">");
            yield return Click(ButtonCenter(next));yield return Ready();Assert.AreEqual(1,Groups().Length);Assert.IsNotNull(Group(entities[6]));
            var previous=Roster.GetComponentsInChildren<Button>().Single(b=>b.name=="<");
            yield return Click(ButtonCenter(previous));yield return Ready();Assert.AreEqual(6,Groups().Length);
            yield return Click(ButtonCenter(next));yield return Ready();yield return Click(ButtonCenter(Group(entities[6])));yield return Ready();
            CollectionAssert.AreEqual(new[]{entities[6].id},game.Controls.Selected);Assert.AreEqual(1,Groups().Length);
        }
    }
}
