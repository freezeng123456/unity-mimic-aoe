using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Frontier
{
    public enum CityPlate { Town, Trade, Guard }

    // This local gallery never changes a deck, a match snapshot or a network packet.
    public sealed class HomeCityCollection
    {
        [Serializable] sealed class Record
        {
            public string civ;
            public bool trade,guard;
            public CityPlate selected;
            public bool Owns(CityPlate plate)=>plate==CityPlate.Town||plate==CityPlate.Trade&&trade||plate==CityPlate.Guard&&guard;
        }
        [Serializable] sealed class Gallery
        {
            public int schema=1;
            public List<Record> cities=new List<Record>();
        }

        readonly string file;
        readonly RuleCatalog rules;
        Gallery gallery=new Gallery();
        public bool CanSave {get;private set;}=true;
        HomeCityCollection(RuleCatalog catalog,string path){rules=catalog;file=path;}
        public static HomeCityCollection Load(RuleCatalog rules,string directory=null)
        {
            bool inMemory=directory==null&&(Application.isEditor||Application.isBatchMode);
            string path=inMemory?null:Path.Combine(directory??Path.Combine(Application.persistentDataPath,"Account"),"city-plates.json");
            var collection=new HomeCityCollection(rules,path);
            if(inMemory||!File.Exists(path))return collection;
            try
            {
                string json=AccountProgressStore.ReadBounded(path);
                GuidedProgressJson.Validate(json,new[]{"schema","cities","civ","trade","guard","selected"},
                    new[]{"schema","cities"},new[]{"civ","trade","guard","selected"});
                var saved=JsonUtility.FromJson<Gallery>(json);
                if(saved?.schema!=1||saved.cities==null)throw new FormatException();
                var known=new HashSet<string>();
                foreach(var row in saved.cities)
                    if(row==null||rules.Civ(row.civ)==null||!known.Add(row.civ)||!row.Owns(row.selected))
                        throw new FormatException();
                collection.gallery=saved;
            }
            catch(Exception ex)when(ex is ArgumentException||ex is IOException||ex is FormatException||ex is UnauthorizedAccessException)
            {collection.CanSave=false;}
            return collection;
        }

        Record Find(string civ)=>gallery.cities.Find(r=>r.civ==civ);
        public CityPlate Selected(string civ)=>Find(civ)?.selected??CityPlate.Town;
        public bool Owns(string civ,CityPlate plate)=>plate==CityPlate.Town?rules.Civ(civ)!=null:Find(civ)?.Owns(plate)==true;
        public bool Select(string civ,CityPlate plate)
        {
            if(!Owns(civ,plate))return false;
            if(Selected(civ)==plate)return true;
            Find(civ).selected=plate;
            Persist();
            return true;
        }

        public void RecordMatch(World world,int player)
        {
            if(world==null||world.HasScenario||player<0||player>=world.Players.Length)return;
            var owner=world.Players[player];
            // shipsSent counts requests, including blocked or in-transit deliveries.
            bool trade=owner.shipsSent-owner.shipments.Count>=3;
            bool guard=world.IsPlayerWinner(player)&&!owner.resigned&&!owner.eliminated;
            if(!trade&&!guard)return;
            var row=Find(owner.civilization);
            if(row==null){row=new Record{civ=owner.civilization};gallery.cities.Add(row);}
            if((!trade||row.trade)&&(!guard||row.guard))return;
            row.trade|=trade;row.guard|=guard;
            Persist();
        }

        void Persist()
        {
            if(file==null||!CanSave)return;
            try { AccountProgressStore.WriteBytesAtomic(file,Encoding.UTF8.GetBytes(JsonUtility.ToJson(gallery))); }
            catch(Exception ex)when(ex is IOException||ex is UnauthorizedAccessException)
            { CanSave=false; } // Keep local choices for this session, preserve an unreadable original.
        }
    }
}
