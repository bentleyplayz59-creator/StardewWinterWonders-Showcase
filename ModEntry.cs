using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Locations;
using StardewValley.Objects;
using xTile;
using SObject = StardewValley.Object;

namespace StardewWinterWondersShowcase
{
    public sealed class ModEntry : Mod
    {
        private const string LocationId = "BentleyPlayz.StardewWinterWondersShowcase_Showcase";
        private const string MapAssetName = "Maps/BentleyPlayz.StardewWinterWondersShowcase_Showcase";
        private const string InitFlag = "BentleyPlayz.StardewWinterWondersShowcase.Initialized";
        private static readonly string[] Decorations = {
            "ChristmasTree","PresentRed","PresentGreen","PresentBlue","PartyCrackers","GoldStar",
            "TallCandyCane","ShortCandyCane","GarlandFence","GarlandFenceSide","FeastTableLong",
            "FestiveRug","ChairLeft","StumpTable","ChairRight","Igloo","IceSerpent","IceSlime",
            "IceCastle","SnowmanTopHat","SnowmanThin","SnowMound","SnowmanGreenHat","FrostedTree",
            "FrostedBush","FrostedBushSmall","SnowySpringRider","SnowSandbox"
        };

        public override void Entry(IModHelper helper)
        {
            helper.Events.Content.AssetRequested += OnAssetRequested;
            helper.Events.GameLoop.SaveLoaded += OnSaveLoaded;
        }

        private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
        {
            if (e.NameWithoutLocale.IsEquivalentTo(MapAssetName))
            {
                e.LoadFromModFile<Map>("assets/ShowcaseMap.tmx", AssetLoadPriority.Exclusive);
                return;
            }
            if (e.NameWithoutLocale.IsEquivalentTo("Data/Locations"))
            {
                e.Edit(asset =>
                {
                    var data = asset.AsDictionary<string, LocationData>().Data;
                    data[LocationId] = new LocationData {
                        DisplayName = "Winter Wonders Showcase",
                        DefaultArrivalTile = new Point(64, 15),
                        CreateOnLoad = new CreateLocationData { MapPath = MapAssetName },
                        CanPlantHere = false,
                        CanBuildHere = false
                    };
                });
            }
        }

        private void OnSaveLoaded(object? sender, SaveLoadedEventArgs e)
        {
            if (!Context.IsMainPlayer) return;
            GameLocation? location = Game1.getLocationFromName(LocationId);
            if (location == null)
            {
                Monitor.Log("Showcase location was not created; check Data/Locations registration.", LogLevel.Error);
                return;
            }
            if (location.modData.ContainsKey(InitFlag)) return;

            location.objects.Clear();
            location.terrainFeatures.Clear();
            location.largeTerrainFeatures.Clear();
            location.resourceClumps.Clear();
            location.buildings.Clear();
            location.furniture.Clear();

            SpawnEquippedMannequin(location,new Vector2(38,15),
                "(H)BentleyPlayz.StardewWinterWonders_JollyHat",
                "(S)BentleyPlayz.StardewWinterWonders_SantaShirt",
                "(P)BentleyPlayz.StardewWinterWonders_SantaPants",
                "(B)BentleyPlayz.StardewWinterWonders_SantaBoots",true);
            SpawnEquippedMannequin(location,new Vector2(40,15),
                "(H)BentleyPlayz.StardewWinterWonders_ElfHat",
                "(S)BentleyPlayz.StardewWinterWonders_ElfShirt",
                "(P)BentleyPlayz.StardewWinterWonders_ElfPants",
                "(B)BentleyPlayz.StardewWinterWonders_ElfBoots",false);

            PopulateFenceCircles(location);
            PopulateDecorations(location);
            PopulateCraftableDisplays(location);
            location.modData[InitFlag] = "true";
            Monitor.Log("Showcase initialized. Warp with: debug warp "+LocationId+" 64 15",LogLevel.Info);
        }

        private void SpawnEquippedMannequin(GameLocation location,Vector2 tile,string hatId,string shirtId,string pantsId,string bootsId,bool maleVariant)
        {
            try
            {
                if (location.objects.ContainsKey(tile)) return;
                Mannequin mannequin=ItemRegistry.Create<Mannequin>("(M)PlainMannequin");
                mannequin.TileLocation=tile;
                mannequin.displayAsMale.Value=maleVariant;
                mannequin.hat.Value=ItemRegistry.Create<Hat>(hatId);
                mannequin.shirt.Value=ItemRegistry.Create<Clothing>(shirtId);
                mannequin.pants.Value=ItemRegistry.Create<Clothing>(pantsId);
                mannequin.boots.Value=ItemRegistry.Create<Boots>(bootsId);
                location.objects.Add(tile,mannequin);
            }
            catch(Exception ex){Monitor.Log("Mannequin at "+tile+" failed: "+ex.Message,LogLevel.Error);}
        }

        private void PopulateFenceCircles(GameLocation location)
        {
            int[] ids={322,323,324,298};
            int[] centers={10,29,50,70};
            string[] names={"Wood","Stone","Iron","Hardwood"};
            for(int i=0;i<ids.Length;i++)
            {
                Point center=new Point(centers[i],14);
                var ring=new HashSet<Point>();
                for(int step=0;step<24;step++)
                {
                    double angle=Math.PI*2*step/24.0;
                    ring.Add(new Point(center.X+(int)Math.Round(5*Math.Cos(angle)),center.Y+(int)Math.Round(5*Math.Sin(angle))));
                }
                ring.Remove(new Point(center.X,center.Y+5));
                foreach(Point p in ring) TryPlaceFence(location,new Vector2(p.X,p.Y),ids[i]);
                TryPlaceFence(location,new Vector2(center.X,center.Y+5),325);
                Monitor.Log("Added "+names[i]+" fence circle.",LogLevel.Trace);
            }
        }

        private void TryPlaceFence(GameLocation location,Vector2 tile,int id)
        {
            try { if(!location.objects.ContainsKey(tile)) location.objects.Add(tile,ItemRegistry.Create<Fence>("(O)"+id)); }
            catch(Exception ex){Monitor.Log("Fence (O)"+id+" at "+tile+" failed: "+ex.Message,LogLevel.Warn);}
        }

        private void PopulateDecorations(GameLocation location)
        {
            for(int i=0;i<Decorations.Length;i++)
            {
                int x=7+(i%7)*10, y=28+(i/7)*9;
                string id="BentleyPlayz.StardewWinterWonders_"+Decorations[i];
                try
                {
                    Furniture item=ItemRegistry.Create<Furniture>("(F)"+id);
                    item.TileLocation=new Vector2(x,y);
                    location.furniture.Add(item);
                }
                catch(Exception ex){Monitor.Log("Decoration (F)"+id+" failed: "+ex.Message,LogLevel.Warn);}
            }
        }

        private void PopulateCraftableDisplays(GameLocation location)
        {
            string[] ids={"13","HeavyFurnace","163","130","232","256","304","328","248"};
            for(int i=0;i<ids.Length;i++)
            {
                Vector2 tile=new Vector2(8+(i%5)*6,22+(i/5)*3);
                try
                {
                    SObject item=ItemRegistry.Create<SObject>("(BC)"+ids[i]);
                    item.TileLocation=tile;
                    if(!location.objects.ContainsKey(tile)) location.objects.Add(tile,item);
                }
                catch(Exception ex){Monitor.Log("Big craftable (BC)"+ids[i]+" failed: "+ex.Message,LogLevel.Warn);}
            }
        }
    }
}