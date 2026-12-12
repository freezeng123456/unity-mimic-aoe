using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace Frontier
{
    public sealed partial class FrontierHud
    {
        // The two decision sheets share the menu's painted harbor, type and
        // metalwork. Decorative elements never intercept a pointer press.
        private void FinishDecisionSheet(Transform box)
        {
            var bounds=((RectTransform)box).rect;
            float width=bounds.width,height=bounds.height;
            var title=box.GetComponentInChildren<FrontierInterfaceText>();
            title.SetLatinFont(menuTitleFont??font);
            title.color=new Color(.97f,.84f,.59f);
            title.alignment=TextAnchor.MiddleLeft;
            box.GetComponent<Image>().color=new Color(.062f,.064f,.058f,.99f);
            var landscape=Rect(box,"Harbor frieze",new Rect(6,6,width-12,114)).gameObject.AddComponent<RawImage>();
            landscape.texture=MainMenuLandscape();
            landscape.uvRect=new Rect(.035f,.372f,.93f,.22f);
            landscape.color=new Color(.58f,.55f,.47f,.58f);
            landscape.raycastTarget=false;
            landscape.transform.SetAsFirstSibling();
            MenuLine(box,new Rect(6,119,width-12,1),MenuStroke);
            foreach(float y in new[]{4,height-5})
            {
                MenuLine(box,new Rect(9,y,width-18,1),MenuBrass);
                MenuLozenge(box,6,y,5,MenuBrass);
                MenuLozenge(box,width-6,y,5,MenuBrass);
            }
            foreach(float x in new[]{5,width-6})MenuLine(box,new Rect(x,7,1,height-14),MenuStroke);

            foreach(var button in box.GetComponentsInChildren<Button>())
            {
                if(button.name.Contains("\n"))continue;
                bool primary=button.name=="DONE";
                button.targetGraphic=button.image;
                button.image.color=primary?new Color(.35f,.254f,.125f):new Color(.12f,.116f,.09f,.84f);
                var caption=button.GetComponentInChildren<Text>();
                caption.alignment=TextAnchor.MiddleCenter;
                caption.color=primary?new Color(1,.91f,.73f):MenuText;
                caption.resizeTextForBestFit=true;
                caption.resizeTextMinSize=12;
                caption.resizeTextMaxSize=17;
            }
        }

        private void IllustrateDecision(Button button,int era,EntityDef subject,Cost crates,TechDef study,
            bool ageChoice,bool chosen=false)
        {
            var row=(RectTransform)button.transform;
            float width=row.rect.width,height=row.rect.height;
            float side=ageChoice?96:78;
            float top=(height-side)*.5f;
            var art=new Rect(13,top,side,side);
            button.targetGraphic=button.image;
            button.image.color=chosen?new Color(.127f,.156f,.145f):new Color(.113f,.111f,.092f);
            var tint=button.colors;
            tint.highlightedColor=new Color(1.64f,1.55f,1.28f);
            tint.selectedColor=new Color(1.25f,1.19f,1.08f);
            tint.disabledColor=new Color(.74f,.72f,.68f);
            tint.fadeDuration=.10f;
            button.colors=tint;

            var caption=button.GetComponentInChildren<FrontierInterfaceText>();
            Position(caption.rectTransform,art.xMax+17,5,width-art.xMax-28,height-10);
            caption.color=button.interactable?new Color(.96f,.836f,.598f):MenuSoftText;
            caption.resizeTextForBestFit=true;
            caption.resizeTextMinSize=12;
            caption.resizeTextMaxSize=ageChoice?20:17;
            caption.verticalOverflow=VerticalWrapMode.Truncate;
            caption.FormatAfterTranslation(DecisionText);

            MenuLine(row,new Rect(0,height-1,width,1),MenuStroke);
            MenuLine(row,new Rect(art.x-2,art.y-2,side+4,side+4),chosen?MenuBrass:MenuStroke);
            MenuLine(row,art,new Color(.079f,.069f,.051f));
            if(chosen)
            {
                MenuLine(row,new Rect(0,6,3,height-12),MenuBrass);
                MenuLozenge(row,art.xMax+1,height*.5f,6,MenuBrass);
            }
            if(subject==null&&!ageChoice&&study?.units?.Length==1)
                subject=game.Rules.Entity(study.units[0]);
            if(subject!=null)
            {
                var icon=DecisionGlyph(row,art,subject.kind==EntityKind.Building?
                    BattleCommandIcon.Glyph.Fort:BattleCommandIcon.Glyph.Group);
                var portrait=AddEntityPortrait(row,art,icon);
                int owner=game.InMenu?0:game.LocalPlayerSlot;
                portrait.Bind(subject,game.InMenu?game.PlayerCivilization:game.World.Players[owner].civilization,
                    era,owner,game.InMenu?game.SelectedMap:game.World.MapId,true);
                return;
            }
            var resource=DeliveryPainting(crates);
            if(resource==null&&study!=null&&(study.gather>0||study.factoryIncome>0||study.bankIncome>0))
                resource=ResourcePainting(study.bankIncome>0?ResourceKind.Coin:study.resource);
            if(resource!=null)
            {
                var image=Rect(row,"Delivery artwork",art).gameObject.AddComponent<RawImage>();
                image.texture=resource;
                image.raycastTarget=false;
            }
            else DecisionGlyph(row,art,study!=null?ResearchSymbol(study):BattleCommandIcon.Glyph.Book);
        }

        // Formatting is applied to the translated copy, leaving the original
        // caption available for the next language change and for button input.
        private static string DecisionText(string text)
        {
            if(string.IsNullOrEmpty(text))return text;
            var lines=text.Split('\n');
            if(lines.Length>=3&&!lines[2].StartsWith("<color=",StringComparison.Ordinal))
                lines[2]=string.Join(" · ",lines[2].Split(new[]{" · "},StringSplitOptions.None)
                    .Where(item=>!RepeatedAward(lines[1],item)));
            for(int i=1;i<lines.Length;i++)
                if(lines[i].Length>0&&!lines[i].StartsWith("<color=",StringComparison.Ordinal))
                    lines[i]="<color="+(i==1?"#EEE8D6":"#C5BDAB")+">"+lines[i]+"</color>";
            return string.Join("\n",lines.Where(line=>line.Length>0));
        }

        private static bool RepeatedAward(string description,string item)
        {
            // Only suppress a complete, identical localized payout. In particular
            // "5" must not match "15", nor a generic rider a named regiment.
            bool Mentions(string phrase)
            {
                int at=description.IndexOf(phrase,StringComparison.Ordinal);
                if(at<0||(at>0&&char.IsDigit(description[at-1])))return false;
                int end=at+phrase.Length;
                return end==description.Length||!char.IsLetterOrDigit(description[end])||description[end]=='和';
            }
            const string crates="物资箱：";
            if(item.StartsWith(crates,StringComparison.Ordinal))
                return item.Substring(crates.Length).Split(new[]{" / "},StringSplitOptions.None).All(Mentions);
            int cross=item.IndexOf('×');
            if(cross<=0||!int.TryParse(item.Substring(0,cross),out int count))return false;
            string unit=item.Substring(cross+1).Trim();
            foreach(char classifier in "名辆门头艘只个座位")
                if(Mentions(count+" "+classifier+unit))return true;
            return false;
        }

        private BattleCommandIcon DecisionGlyph(Transform row,Rect art,BattleCommandIcon.Glyph glyph)
        {
            float side=art.height*.60f;
            var mark=Rect(row,"Decision emblem",new Rect(art.center.x-side*.5f,art.center.y-side*.5f,side,side))
                .gameObject.AddComponent<BattleCommandIcon>();
            mark.Symbol=glyph;
            mark.color=MenuBrass;
            mark.raycastTarget=false;
            return mark;
        }

        private static Texture2D DeliveryPainting(Cost crates)
        {
            int kinds=(crates.food>0?1:0)+(crates.wood>0?1:0)+(crates.coin>0?1:0);
            if(kinds==0)return null;
            return ResourcePainting(kinds>1?ResourceKind.None:crates.food>0?ResourceKind.Food:
                crates.wood>0?ResourceKind.Wood:ResourceKind.Coin);
        }

        private static Texture2D ResourcePainting(ResourceKind kind)
        {
            string resource=kind switch
            {
                ResourceKind.Food=>"food",ResourceKind.Wood=>"wood",ResourceKind.Coin=>"coin",_=>"mixed"
            };
            return Resources.Load<Texture2D>("ShipmentArt187/"+resource);
        }
    }
}
