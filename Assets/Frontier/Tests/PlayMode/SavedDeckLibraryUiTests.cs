using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Frontier.Tests
{
    public sealed class SavedDeckLibraryUiTests : NativeInputFixture
    {
        private const BindingFlags PrivateInstance=BindingFlags.Instance|BindingFlags.NonPublic;

        [UnityTest] public IEnumerator NamedDeckEditorUsesTheSelectedCardsInASkirmish()
        {
            string directory=Path.Combine(Path.GetTempPath(),"Frontier-deck-ui-"+Guid.NewGuid().ToString("N"));
            foreach(var field in new[]{"reportDirectoryOverride","replayDirectoryOverride"})
                typeof(GameController).GetField(field,PrivateInstance).SetValue(game,Path.Combine(directory,field));
            string preferences=Path.Combine(directory,"Preferences");
            var library=SavedDeckLibrary.Load(game.Rules,preferences);
            typeof(GameController).GetProperty(nameof(GameController.SavedDecks)).GetSetMethod(true)
                .Invoke(game,new object[]{library});
            try
            {
                game.ReturnToMenu();
                string civilization=game.PlayerCivilization;
                var cards=DeckLibrary.Available(game.Rules,civilization).Take(2).ToArray();
                game.SelectedDeck.Clear();
                game.SelectedDeck.AddRange(cards.Select(c=>c.id));
                game.Hud.ShowMenu();
                yield return Ready();yield return OpenSkirmishSetup();

                yield return Click(ButtonCenter(FindButton("EDIT DECK")));
                yield return Click(ButtonCenter(FindButton("[IN DECK] "+cards[0].name+" · AGE ")));
                yield return Press(Key.Escape);
                Assert.AreEqual("EDIT DECK 1/"+game.Rules.deckCapacity,FindButton("EDIT DECK").name);
                yield return Click(ButtonCenter(FindButton("EDIT DECK")));
                yield return Click(ButtonCenter(ModalButton("SAVED DECKS")));
                yield return TypeDeckName("Trade opening");
                yield return Click(ButtonCenter(FindButton("SAVE AS NEW")));
                CollectionAssert.AreEqual(new[]{cards[1].id},Plan(civilization,"Trade opening").Cards);

                yield return Click(ButtonCenter(FindButton("BACK")));
                yield return Click(ButtonCenter(FindButton("[ADD] "+cards[0].name+" · AGE ")));
                yield return Click(ButtonCenter(ModalButton("SAVED DECKS")));
                yield return TypeDeckName("River fleet");
                yield return Click(ButtonCenter(FindButton("SAVE AS NEW")));
                CollectionAssert.AreEqual(new[]{cards[1].id,cards[0].id},Plan(civilization,"River fleet").Cards);
                var reloaded=SavedDeckLibrary.Load(game.Rules,preferences).ForCivilization(civilization);
                CollectionAssert.AreEquivalent(new[]{"Trade opening","River fleet"},reloaded.Select(plan=>plan.Name));

                yield return Click(ButtonCenter(RowButton("Trade opening","REPLACE")));
                yield return Click(ButtonCenter(FindButton("CANCEL")));
                CollectionAssert.AreEqual(new[]{cards[1].id},Plan(civilization,"Trade opening").Cards);
                yield return Click(ButtonCenter(RowButton("Trade opening","USE")));
                Assert.AreEqual("Trade opening",game.SelectedSavedDeckName);

                yield return Click(ButtonCenter(RowButton("River fleet","REPLACE")));
                yield return Click(ButtonCenter(FindButton("CONFIRM REPLACE")));
                CollectionAssert.AreEqual(new[]{cards[1].id},Plan(civilization,"River fleet").Cards);
                yield return Click(ButtonCenter(RowButton("River fleet","USE")));
                Assert.AreEqual("River fleet",game.SelectedSavedDeckName);
                yield return Click(ButtonCenter(RowButton("Trade opening","USE")));
                Assert.AreEqual("Trade opening",game.SelectedSavedDeckName);
                yield return Click(ButtonCenter(RowButton("River fleet","DELETE")));
                yield return Click(ButtonCenter(FindButton("CANCEL")));
                Assert.AreEqual(2,game.SavedDecks.ForCivilization(civilization).Count);
                yield return Click(ButtonCenter(RowButton("River fleet","DELETE")));
                yield return Click(ButtonCenter(FindButton("CONFIRM DELETE")));
                Assert.AreEqual(1,game.SavedDecks.ForCivilization(civilization).Count);

                yield return Press(Key.Escape);
                yield return Press(Key.Escape);
                Assert.IsTrue(session.GetComponentsInChildren<Text>().Any(label=>label.text=="Next match: Trade opening"));
                yield return BeginSkirmishFromMenu();
                Assert.IsFalse(game.InMenu);
                CollectionAssert.AreEqual(new[]{cards[1].id},game.World.Players[0].deck);
                CollectionAssert.AreEqual(DeckLibrary.Preset(game.Rules,game.OpponentCivilization,"military"),
                    game.World.Players[1].deck);
            }
            finally
            {
                typeof(GameController).GetMethod("FinishReplayFileWrites",PrivateInstance).Invoke(game,null);
                if(Directory.Exists(directory))Directory.Delete(directory,true);
            }
        }

        private SavedDeckPlan Plan(string civilization,string name)=>
            game.SavedDecks.ForCivilization(civilization).Single(plan=>plan.Name==name);

        private Button RowButton(string name,string action)=>
            session.GetComponentsInChildren<Transform>().Single(t=>t.name=="Saved deck row "+name)
                .GetComponentsInChildren<Button>().Single(b=>b.name==action);

        private Button ModalButton(string action)=>
            session.GetComponentsInChildren<Transform>().Single(t=>t.name=="Modal dim")
                .GetComponentsInChildren<Button>().Single(b=>b.name==action);

        private IEnumerator TypeDeckName(string name)
        {
            var input=session.GetComponentsInChildren<InputField>().Single(field=>field.name=="Deck name");
            var rect=(RectTransform)input.transform;
            yield return Click(RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center)));
            Assert.IsTrue(input.isFocused,"The real pointer must focus the deck name field");
            foreach(char character in name)input.ProcessEvent(new Event{type=EventType.KeyDown,character=character});
            Assert.AreEqual(name,input.text);
        }
    }
}
