using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        private EntityPortraits portraits;
        private EntityPortraitBinding selectionPortrait;

        private EntityPortraitBinding AddEntityPortrait(Transform parent,Rect bounds,Graphic fallback)
        {
            if(portraits==null)portraits=gameObject.AddComponent<EntityPortraits>();
            var image=Rect(parent,"Model portrait",bounds).gameObject.AddComponent<RawImage>();
            image.raycastTarget=false;image.enabled=false;
            var binding=image.gameObject.AddComponent<EntityPortraitBinding>();
            binding.Initialize(portraits,image,fallback,game);
            return binding;
        }

        private void BindEntityPortrait(EntityPortraitBinding portrait,EntityDef definition,int owner,bool available=true)
        {
            var world=game.World;
            var player=owner>=0&&owner<world.Players.Length?world.Players[owner]:null;
            portrait.Bind(definition,player?.civilization,player?.age??1,owner,world.MapId,available);
        }

        private EntityDef ProductionPortrait(string caption)
        {
            if(!caption.Contains("\n"))return null;
            string name=caption.Split('\n')[0];
            string civilization=game.World.Players[game.ObserverPlayer].civilization;
            foreach(var definition in game.Rules.entities)
            {
                string displayName=UnitDisplayName(definition,civilization);
                if(name==displayName||name.StartsWith(displayName+" ×",System.StringComparison.Ordinal))return definition;
            }
            return null;
        }
    }

    internal sealed class EntityPortraitBinding : MonoBehaviour
    {
        private EntityPortraits source;
        private RawImage image;
        private Graphic fallback;
        private GameController game;
        private EntityDef definition;
        private string civilization,mapId;
        private int age,owner;

        public void Initialize(EntityPortraits service,RawImage target,Graphic placeholder,GameController controller)
        {source=service;image=target;fallback=placeholder;game=controller;}

        public void Bind(EntityDef next,string civ,int era,int player,string map,bool available)
        {
            definition=next;civilization=civ;age=era;owner=player;mapId=map;
            image.color=available?Color.white:new Color(.40f,.40f,.40f,.72f);
            Refresh();
        }

        private void Update()=>Refresh();
        private void Refresh()
        {
            if(source==null||image==null)return;
            var players=game?.World?.Players;
            var player=players!=null&&owner>=0&&owner<players.Length?players[owner]:null;
            var variant=SkinnedTroopBodies.VariantFor(definition?.id,player);
            var texture=source.Request(definition,civilization,age,owner,mapId,game?.View?.SkinnedUnits,variant);
            image.texture=texture;image.enabled=texture!=null;
            if(fallback!=null)fallback.enabled=texture==null;
        }
    }
}
