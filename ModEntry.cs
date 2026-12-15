using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData.Locations;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using xTile;
using SObject = StardewValley.Object;

namespace StardewWinterWondersShowcase
{
 public sealed class ModEntry : Mod
 {
  private const string LocationId="BentleyPlayz.StardewWinterWondersShowcase_Showcase";
  private const string MapAssetName="Maps/BentleyPlayz.StardewWinterWondersShowcase_Showcase";
  private const string InitFlag="BentleyPlayz.StardewWinterWondersShowcase.Initialized.v3";
  private static readonly string[] Decorations={"ChristmasTree","PresentRed","PresentGreen","PresentBlue","PartyCrackers","GoldStar","TallCandyCane","ShortCandyCane","GarlandFence","GarlandFenceSide","FeastTableLong","FestiveRug","ChairLeft","StumpTable","ChairRight","Igloo","IceSerpent","IceSlime","IceCastle","SnowmanTopHat","SnowmanThin","SnowMound","SnowmanGreenHat","FrostedTree","FrostedBush","FrostedBushSmall","SnowySpringRider","SnowSandbox"};
  public override void Entry(IModHelper helper){helper.Events.Content.AssetRequested+=OnAssetRequested;helper.Events.GameLoop.SaveLoaded+=OnSaveLoaded;}
  private void OnAssetRequested(object? sender,AssetRequestedEventArgs e)
  {
   if(e.NameWithoutLocale.IsEquivalentTo(MapAssetName)){e.LoadFromModFile<Map>("assets/ShowcaseMap.tmx",AssetLoadPriority.Exclusive);return;}
   if(e.NameWithoutLocale.IsEquivalentTo("Data/Locations")) e.Edit(asset=>{
    var data=asset.AsDictionary<string,LocationData>().Data;
    data[LocationId]=new LocationData{DisplayName="Winter Wonders Showcase",DefaultArrivalTile=new Point(64,15),CreateOnLoad=new CreateLocationData{MapPath=MapAssetName},CanPlantHere=false};
   });
  }
  private void OnSaveLoaded(object? sender,SaveLoadedEventArgs e)
  {
   if(!Context.IsMainPlayer)return;
   GameLocation? loc=Game1.getLocationFromName(LocationId);
   if(loc==null){Monitor.Log("Showcase location was not created; check Data/Locations registration.",LogLevel.Error);return;}
   if(loc.modData.ContainsKey(InitFlag))return;
   loc.objects.Clear();loc.terrainFeatures.Clear();loc.largeTerrainFeatures.Clear();loc.resourceClumps.Clear();loc.buildings.Clear();loc.furniture.Clear();
   int startX=4,endX=76,startY=8,endY=58;
   for(int x=startX;x<=endX;x++)
   {
    for(int y=startY;y<=endY;y++)
    {
     Vector2 tile=new Vector2(x,y);
     if(loc.isTilePassable(new xTile.Dimensions.Location(x,y),Game1.viewport)&&!loc.isWaterTile(x,y))
     {
      var floor=new Flooring("9");
      floor.Location=loc;
      loc.terrainFeatures[tile]=floor;
     }
    }
   }
   SpawnMannequin(loc,new Vector2(38,15),"(H)BentleyPlayz.StardewWinterWonders_JollyHat","(S)BentleyPlayz.StardewWinterWonders_SantaShirt","(P)BentleyPlayz.StardewWinterWonders_SantaPants","(B)BentleyPlayz.StardewWinterWonders_SantaBoots");
   SpawnMannequin(loc,new Vector2(40,15),"(H)BentleyPlayz.StardewWinterWonders_ElfHat","(S)BentleyPlayz.StardewWinterWonders_ElfShirt","(P)BentleyPlayz.StardewWinterWonders_ElfPants","(B)BentleyPlayz.StardewWinterWonders_ElfBoots");
   AddFenceCircles(loc);AddDecorations(loc);AddCraftables(loc);
   loc.modData[InitFlag]="true";
   Monitor.Log("Showcase initialized. Warp with: debug warp "+LocationId+" 64 15",LogLevel.Info);
  }
  private void SpawnMannequin(GameLocation location,Vector2 tile,string hat,string shirt,string pants,string boots)
  {
   try
   {
    if(location.objects.ContainsKey(tile))return;
    Mannequin mannequin=ItemRegistry.Create<Mannequin>("(M)PlainMannequin");
    mannequin.Location=location;
    mannequin.TileLocation=tile;
    mannequin.hat.Value=ItemRegistry.Create<Hat>(hat);
    mannequin.shirt.Value=ItemRegistry.Create<Clothing>(shirt);
    mannequin.pants.Value=ItemRegistry.Create<Clothing>(pants);
    mannequin.boots.Value=ItemRegistry.Create<Boots>(boots);
    location.objects.Add(tile,mannequin);
    mannequin.Location=location;
   }
   catch(Exception ex){Monitor.Log("Mannequin at "+tile+" failed: "+ex,LogLevel.Error);}
  }
  private void AddFenceCircles(GameLocation location)
  {
   int[] ids={322,323,324,298},centers={10,29,50,70};string[] names={"Wood","Stone","Iron","Hardwood"};
   for(int i=0;i<ids.Length;i++)
   {
    Point center=new Point(centers[i],14);var ring=new HashSet<Point>();
    for(int s=0;s<24;s++){double a=Math.PI*2*s/24.0;ring.Add(new Point(center.X+(int)Math.Round(5*Math.Cos(a)),center.Y+(int)Math.Round(5*Math.Sin(a))));}
    ring.Remove(new Point(center.X,center.Y+5));
    foreach(Point p in ring)TryFence(location,new Vector2(p.X,p.Y),ids[i],false);
    TryFence(location,new Vector2(center.X,center.Y+5),325,true);
    Monitor.Log("Placed "+names[i]+" fence ring.",LogLevel.Trace);
   }
  }
  private void TryFence(GameLocation location,Vector2 tile,int unqualifiedId,bool isGate)
  {
   try
   {
    if(location.objects.ContainsKey(tile))return;
    Fence fence=new Fence(tile,unqualifiedId.ToString(),isGate);
    fence.Location=location;
    location.objects.Add(tile,fence);
    fence.Location=location;
   }
   catch(Exception ex){Monitor.Log("Fence (O)"+unqualifiedId+" failed: "+ex,LogLevel.Warn);}
  }
  private void AddDecorations(GameLocation loc)
  {
   for(int i=0;i<Decorations.Length;i++){int x=7+(i%7)*10,y=28+(i/7)*9;string id="BentleyPlayz.StardewWinterWonders_"+Decorations[i];try{Furniture f=ItemRegistry.Create<Furniture>("(F)"+id);f.TileLocation=new Vector2(x,y);loc.furniture.Add(f);}catch(Exception ex){Monitor.Log("Decoration (F)"+id+" failed: "+ex.Message,LogLevel.Warn);}}
  }
  private void AddCraftables(GameLocation loc)
  {
   string[] ids={"13","HeavyFurnace","163","130","232","256","304","328","248"};
   for(int i=0;i<ids.Length;i++){Vector2 tile=new Vector2(8+(i%5)*6,22+(i/5)*3);try{SObject item=ItemRegistry.Create<SObject>("(BC)"+ids[i]);item.TileLocation=tile;if(!loc.objects.ContainsKey(tile))loc.objects.Add(tile,item);}catch(Exception ex){Monitor.Log("Big craftable (BC)"+ids[i]+" failed: "+ex.Message,LogLevel.Warn);}}
  }
 }
}