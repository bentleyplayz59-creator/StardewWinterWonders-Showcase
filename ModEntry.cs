using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.GameData.Locations;
using StardewValley.GameData.LocationContexts;
using StardewValley.GameData;
using StardewValley.Objects;
using xTile;
using xTile.Dimensions;
using xTile.Layers;
using xTile.Tiles;
using SObject = StardewValley.Object;

namespace StardewWinterWondersShowcase
{
 public sealed class ModEntry : Mod
 {
  private const string LocationId="BentleyPlayz.StardewWinterWondersShowcase_Showcase";
  private const string MapAssetName="Maps/BentleyPlayz.StardewWinterWondersShowcase_Showcase";
  private const string LocationContextId="BentleyPlayz.StardewWinterWondersShowcase.Spring";
  private const string MaleMannequinId="BentleyPlayz.StardewWinterWondersShowcase_MaleMannequin";
  private const string FemaleMannequinId="BentleyPlayz.StardewWinterWondersShowcase_FemaleMannequin";
  private const string InitFlag="BentleyPlayz.StardewWinterWondersShowcase.Initialized.v8";
  private const string SignFlag="BentleyPlayz.StardewWinterWondersShowcase.Signs.v2";
  private const string ShowcaseBuildingKey="BentleyPlayz.StardewWinterWondersShowcase.ShowcaseBuilding";
  private const string ShowcaseReturnDoorKey="BentleyPlayz.StardewWinterWondersShowcase.ShowcaseReturnDoor";
  private const string EntranceDoorId="BentleyPlayz.StardewWinterWondersShowcase_EntranceDoor";
  private const string ReturnDoorId="BentleyPlayz.StardewWinterWondersShowcase_ReturnDoor";
  private const string DoorTextureAsset="Mods/BentleyPlayz.StardewWinterWondersShowcase/ShowcaseDoors";
  // Data/Furniture entries are '/'-delimited strings, so a texture path containing '/' gets split
  // and the game ends up loading just "Mods". Backslashes survive the split and are normalized by the game.
  private const string DoorTextureFurnitureField="Mods\\BentleyPlayz.StardewWinterWondersShowcase\\ShowcaseDoors";
  private const string DoorGrantFlag="BentleyPlayz.StardewWinterWondersShowcase.DoorsGranted";
  private const string OriginLocationKey="BentleyPlayz.StardewWinterWondersShowcase.OriginLocation";
  private const string OriginXKey="BentleyPlayz.StardewWinterWondersShowcase.OriginX";
  private const string OriginYKey="BentleyPlayz.StardewWinterWondersShowcase.OriginY";
  // A door only reacts to a tap once it has been standing in the world this many ticks (60 ticks = 1 second).
  // This stops the tap that PLACES the door from also being read as a tap that USES it.
  private const int DoorMinAgeTicks=45;
  // After any warp, ignore door taps for this many ticks so the arrival tap can't bounce you straight back.
  private const int WarpCooldownTicks=60;
  private readonly Dictionary<Furniture,int> doorFirstSeen=new Dictionary<Furniture,int>();
  private int lastWarpTick=-100000;
  private static readonly string[] Decorations={"ChristmasTree","PresentRed","PresentGreen","PresentBlue","PartyCrackers","GoldStar","TallCandyCane","ShortCandyCane","GarlandFence","GarlandFenceSide","FeastTableLong","FestiveRug","ChairLeft","StumpTable","ChairRight","Igloo","IceSerpent","IceSlime","IceCastle","SnowmanTopHat","SnowmanThin","SnowMound","SnowmanGreenHat","FrostedTree","FrostedBush","FrostedBushSmall","SnowySpringRider","SnowSandbox"};
  public override void Entry(IModHelper helper)
  {
   helper.Events.Content.AssetRequested+=OnAssetRequested;
   helper.Events.GameLoop.SaveLoaded+=OnSaveLoaded;
   helper.Events.GameLoop.UpdateTicked+=OnUpdateTicked;
   helper.Events.Input.ButtonPressed+=OnButtonPressed;
  }
  private void OnAssetRequested(object? sender,AssetRequestedEventArgs e)
  {
   if(e.NameWithoutLocale.IsEquivalentTo(MapAssetName))
   {
    e.LoadFromModFile<Map>("assets/ShowcaseMap.tmx",AssetLoadPriority.Exclusive);
    e.Edit(asset=>SmoothGround(asset.AsMap().Data));
    return;
   }
   if(e.NameWithoutLocale.IsEquivalentTo(DoorTextureAsset)){e.LoadFromModFile<Texture2D>("assets/ShowcaseDoors.png",AssetLoadPriority.Exclusive);return;}
   if(e.NameWithoutLocale.IsEquivalentTo("Data/Furniture")) e.Edit(asset=>{
    var furniture=asset.AsDictionary<string,string>().Data;
    furniture[EntranceDoorId]=EntranceDoorId+"/decor/2 3/2 2/1/0/2/Showcase Entrance Door/0/"+DoorTextureFurnitureField+"/true";
    furniture[ReturnDoorId]=ReturnDoorId+"/decor/2 3/2 2/1/0/2/Showcase Return Door/2/"+DoorTextureFurnitureField+"/true";
   });
   if(e.NameWithoutLocale.IsEquivalentTo("Data/LocationContexts")) e.Edit(asset=>{
    var contexts=asset.AsDictionary<string,LocationContextData>().Data;
    contexts[LocationContextId]=new LocationContextData{SeasonOverride=Season.Spring};
   });
   if(e.NameWithoutLocale.IsEquivalentTo("Data/Mannequins")) e.Edit(asset=>{
    var mannequins=asset.AsDictionary<string,MannequinData>().Data;
    mannequins[MaleMannequinId]=new MannequinData{DisplayName="Showcase Mannequin",Description="A mannequin for displaying the Winter Wonders outfit.",Texture="TileSheets/Mannequins",FarmerTexture="Characters/Farmer/farmer_base",DisplaysClothingAsMale=true};
    mannequins[FemaleMannequinId]=new MannequinData{DisplayName="Showcase Mannequin",Description="A mannequin for displaying the Winter Wonders outfit.",Texture="TileSheets/Mannequins",FarmerTexture="Characters/Farmer/farmer_base",DisplaysClothingAsMale=false};
   });
   if(e.NameWithoutLocale.IsEquivalentTo("Data/Locations")) e.Edit(asset=>{
    var data=asset.AsDictionary<string,LocationData>().Data;
    data[LocationId]=new LocationData{DisplayName="Winter Wonders Showcase",DefaultArrivalTile=new Point(64,15),CreateOnLoad=new CreateLocationData{MapPath=MapAssetName},CanPlantHere=false};
   });
  }

  // The map's whole Back layer is one tile from the small "extra_tiles" sheet, which is a grass-to-dirt EDGE piece
  // (grass with an orange corner). Repeated across the map it looks like orange triangles all over the ground.
  // Swap every one of those for the plain grass tile (index 351) from the main spring outdoors sheet.
  private void SmoothGround(Map map)
  {
   try
   {
    Layer? back=map.GetLayer("Back");
    TileSheet? extra=map.GetTileSheet("extra_tiles");
    TileSheet? grassSheet=map.GetTileSheet("untitled tile sheet");
    if(back==null||extra==null||grassSheet==null){Monitor.Log("Couldn't smooth the Showcase ground: Back layer or tilesheets not found.",LogLevel.Warn);return;}
    int replaced=0;
    for(int x=0;x<back.LayerWidth;x++)
    {
     for(int y=0;y<back.LayerHeight;y++)
     {
      Tile? tile=back.Tiles[x,y];
      if(tile!=null&&tile.TileSheet.Id==extra.Id)
      {
       back.Tiles[x,y]=new StaticTile(back,grassSheet,BlendMode.Alpha,351);
       replaced++;
      }
     }
    }
    Monitor.Log("Smoothed the Showcase ground: replaced "+replaced+" tiles with plain grass.",LogLevel.Debug);
   }
   catch(Exception ex){Monitor.Log("Couldn't smooth the Showcase ground: "+ex,LogLevel.Warn);}
  }

  private void OnSaveLoaded(object? sender,SaveLoadedEventArgs e)
  {
   if(!Context.IsMainPlayer)return;
   GrantDoorItems();
   GameLocation? loc=Game1.getLocationFromName(LocationId);
   if(loc==null){Monitor.Log("Showcase location was not created; check Data/Locations registration.",LogLevel.Error);return;}
   if(loc.modData.ContainsKey(InitFlag))
   {
    // Repair object location references on existing saves, then add the new building displays and permanent return door.
    RestoreObjectLocations(loc);
    EnsureShowcaseBuildings(loc);
    EnsureReturnDoor(loc);
    if(!loc.modData.ContainsKey(SignFlag)){AddItemSigns(loc);loc.modData[SignFlag]="true";}
    return;
   }
   loc.objects.Clear();loc.terrainFeatures.Clear();loc.largeTerrainFeatures.Clear();loc.resourceClumps.Clear();loc.buildings.Clear();loc.furniture.Clear();
   SpawnEquippedMannequin(loc,new Vector2(38,15),"(H)BentleyPlayz.StardewWinterWonders_JollyHat","(S)BentleyPlayz.StardewWinterWonders_SantaShirt","(P)BentleyPlayz.StardewWinterWonders_SantaPants","(B)BentleyPlayz.StardewWinterWonders_SantaBoots",false);
   SpawnEquippedMannequin(loc,new Vector2(40,15),"(H)BentleyPlayz.StardewWinterWonders_ElfHat","(S)BentleyPlayz.StardewWinterWonders_ElfShirt","(P)BentleyPlayz.StardewWinterWonders_ElfPants","(B)BentleyPlayz.StardewWinterWonders_ElfBoots",true);
   AddFenceCircles(loc);AddDecorations(loc);AddCraftables(loc);
   EnsureShowcaseBuildings(loc);EnsureReturnDoor(loc);RestoreObjectLocations(loc);
   AddItemSigns(loc);
   loc.modData[SignFlag]="true";
   loc.modData[InitFlag]="true";
   Monitor.Log("Showcase initialized. Warp with: debug warp "+LocationId+" 64 15",LogLevel.Info);
  }

  private void GrantDoorItems()
  {
   if(Game1.player.modData.ContainsKey(DoorGrantFlag))return;
   try
   {
    Game1.player.addItemByMenuIfNecessary(ItemRegistry.Create<Furniture>("(F)"+EntranceDoorId));
    Game1.player.addItemByMenuIfNecessary(ItemRegistry.Create<Furniture>("(F)"+ReturnDoorId));
    Game1.player.modData[DoorGrantFlag]="true";
    Monitor.Log("Granted the Showcase Entrance Door and Showcase Return Door.",LogLevel.Info);
   }
   catch(Exception ex){Monitor.Log("Couldn't grant Showcase doors: "+ex,LogLevel.Error);}
  }

  // Remember the tick on which each placed door was first seen in the current location, so a door that was
  // JUST placed can't be used by the very tap that placed it.
  private void OnUpdateTicked(object? sender,UpdateTickedEventArgs e)
  {
   if(!Context.IsWorldReady)return;
   GameLocation? location=Game1.currentLocation;
   if(location==null)return;
   int now=(int)Game1.ticks;
   var seenNow=new Dictionary<Furniture,int>();
   foreach(Furniture furniture in location.furniture)
   {
    string id=furniture.ItemId;
    if(id!=EntranceDoorId&&id!=ReturnDoorId)continue;
    seenNow[furniture]=doorFirstSeen.TryGetValue(furniture,out int first)?first:now;
   }
   doorFirstSeen.Clear();
   foreach(var pair in seenNow)doorFirstSeen[pair.Key]=pair.Value;
  }

  // The door sprite is 2x3 tiles but its bounding box is only the bottom 2x2, so the top sprite row
  // sits one tile above the furniture's TileLocation. Count that row as part of the door.
  private static bool InDoorArea(Vector2 tile,Vector2 origin)
  {
   return tile.X>=origin.X&&tile.X<origin.X+2&&tile.Y>=origin.Y-1&&tile.Y<origin.Y+2;
  }

  private void OnButtonPressed(object? sender,ButtonPressedEventArgs e)
  {
   if(!Context.IsWorldReady||Game1.eventUp||Game1.activeClickableMenu!=null)return;
   // Desktop/controller use the action button; on Android a tap arrives as a mouse click (MouseLeft).
   bool isInteract=e.Button.IsActionButton()||e.Button.IsUseToolButton()||e.Button==SButton.MouseLeft;
   if(!isInteract)return;
   int now=(int)Game1.ticks;
   if(now-lastWarpTick<WarpCooldownTicks)return;
   GameLocation location=Game1.currentLocation;
   Vector2 grabTile=Game1.player.GetGrabTile();
   Vector2 tapTile=e.Cursor.Tile;
   foreach(Furniture furniture in location.furniture)
   {
    string id=furniture.ItemId;
    if(id!=EntranceDoorId&&id!=ReturnDoorId)continue;
    Vector2 origin=furniture.TileLocation;
    bool hit=InDoorArea(grabTile,origin)||InDoorArea(tapTile,origin);
    if(!hit)continue;
    // Only a door that has been standing for a moment counts; the tap that placed it does not.
    bool known=doorFirstSeen.TryGetValue(furniture,out int firstSeen);
    int age=known?now-firstSeen:0;
    Monitor.Log("Door input: button="+e.Button+" tap="+tapTile+" grab="+grabTile+" doorOrigin="+origin+" age="+(known?age.ToString():"new")+" door="+(id==EntranceDoorId?"entrance":"return"),LogLevel.Debug);
    if(!known||age<DoorMinAgeTicks)continue;
    Helper.Input.Suppress(e.Button);
    lastWarpTick=now;
    if(id==EntranceDoorId)
    {
     if(location.Name!=LocationId)
     {
      Game1.player.modData[OriginLocationKey]=location.Name;
      Game1.player.modData[OriginXKey]=((int)Game1.player.Tile.X).ToString();
      Game1.player.modData[OriginYKey]=((int)Game1.player.Tile.Y).ToString();
     }
     Monitor.Log("Entering the Showcase.",LogLevel.Info);
     Game1.warpFarmer(LocationId,64,15,false);
    }
    else
    {
     string destination="Farm";int x=64,y=15;
     if(Game1.player.modData.TryGetValue(OriginLocationKey,out string savedLocation)&&!string.IsNullOrWhiteSpace(savedLocation))destination=savedLocation;
     if(Game1.player.modData.TryGetValue(OriginXKey,out string savedX))int.TryParse(savedX,out x);
     if(Game1.player.modData.TryGetValue(OriginYKey,out string savedY))int.TryParse(savedY,out y);
     Monitor.Log("Leaving the Showcase to "+destination+" "+x+","+y+".",LogLevel.Info);
     Game1.warpFarmer(destination,x,y,false);
    }
    return;
   }
  }
  private void SpawnEquippedMannequin(GameLocation location,Vector2 tile,string hatId,string shirtId,string pantsId,string bootsId,bool maleVariant)
  {
   try
   {
    if(location.objects.ContainsKey(tile))return;
    string mannequinId=maleVariant?MaleMannequinId:FemaleMannequinId;
    var mannequin=ItemRegistry.Create<Mannequin>("(M)"+mannequinId);
    mannequin.TileLocation=tile;
    mannequin.Location=location;
    mannequin.placementAction(location,(int)tile.X*64,(int)tile.Y*64,Game1.player);
    if(location.objects.TryGetValue(tile,out SObject placed)&&placed is Mannequin placedMannequin)
    {
     placedMannequin.Location=location;
     placedMannequin.TileLocation=tile;
     if(!string.IsNullOrEmpty(hatId))placedMannequin.hat.Value=ItemRegistry.Create<Hat>(hatId);
     if(!string.IsNullOrEmpty(shirtId))placedMannequin.shirt.Value=ItemRegistry.Create<Clothing>(shirtId);
     if(!string.IsNullOrEmpty(pantsId))placedMannequin.pants.Value=ItemRegistry.Create<Clothing>(pantsId);
     if(!string.IsNullOrEmpty(bootsId))placedMannequin.boots.Value=ItemRegistry.Create<Boots>(bootsId);
    }
    else Monitor.Log("Mannequin placement did not create an object at "+tile,LogLevel.Error);
   }
   catch(Exception ex){Monitor.Log("Mannequin at "+tile+" failed: "+ex,LogLevel.Error);}
  }
  private void AddFenceCircles(GameLocation location)
  {
   int[] ids={322,323,324,298},centers={10,29,50,70};string[] names={"Wood","Stone","Iron","Hardwood"};
   for(int i=0;i<ids.Length;i++)
   {
    Point center=new Point(centers[i],14);var ring=new HashSet<Point>();
    Point previous=new Point(center.X+5,center.Y);
    ring.Add(previous);
    for(int s=1;s<=24;s++)
    {
     double a=Math.PI*2*s/24.0;
     Point target=new Point(center.X+(int)Math.Round(5*Math.Cos(a)),center.Y+(int)Math.Round(5*Math.Sin(a)));
     while(previous!=target)
     {
      int dx=target.X-previous.X,dy=target.Y-previous.Y;
      if(dx!=0&&(dy==0||Math.Abs(dx)>=Math.Abs(dy)))previous.X+=Math.Sign(dx);
      else if(dy!=0)previous.Y+=Math.Sign(dy);
      ring.Add(previous);
     }
    }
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
   for(int i=0;i<Decorations.Length;i++){int x=7+(i%7)*10,y=28+(i/7)*9;string id="BentleyPlayz.StardewWinterWonders_"+Decorations[i];try{Furniture f=ItemRegistry.Create<Furniture>("(F)"+id);f.TileLocation=new Vector2(x,y);f.Location=loc;loc.furniture.Add(f);}catch(Exception ex){Monitor.Log("Decoration (F)"+id+" failed: "+ex.Message,LogLevel.Warn);}}
  }

  private void RestoreObjectLocations(GameLocation loc)
  {
   foreach(var pair in new List<KeyValuePair<Vector2,SObject>>(loc.objects.Pairs))
   {
    pair.Value.Location=loc;
    pair.Value.TileLocation=pair.Key;
   }
   foreach(Furniture furniture in loc.furniture)
    furniture.Location=loc;
  }

  private void EnsureShowcaseBuildings(GameLocation loc)
  {
   if(!Context.IsMainPlayer)return;
   AddShowcaseBuilding(loc,"Silo",new Vector2(3,3));
   AddShowcaseBuilding(loc,"Shipping Bin",new Vector2(11,3));
  }

  private void AddShowcaseBuilding(GameLocation loc,string buildingType,Vector2 tile)
  {
   foreach(Building existing in loc.buildings)
    if(existing.modData.TryGetValue(ShowcaseBuildingKey,out string existingType)&&existingType==buildingType)return;
   try
   {
    Building building=Building.CreateInstanceFromId(buildingType,tile);
    building.parentLocationName.Value=loc.NameOrUniqueName;
    building.daysOfConstructionLeft.Value=0;
    building.modData[ShowcaseBuildingKey]=buildingType;
    loc.buildings.Add(building);
    building.load();
    Monitor.Log("Added Showcase display building: "+buildingType+" at "+tile,LogLevel.Info);
   }
   catch(Exception ex){Monitor.Log("Couldn't add Showcase building '"+buildingType+"': "+ex,LogLevel.Error);}
  }

  private void EnsureReturnDoor(GameLocation loc)
  {
   if(!Context.IsMainPlayer)return;
   Vector2 tile=new Vector2(76,3);
   foreach(Furniture existing in loc.furniture)
    if(existing.ItemId==ReturnDoorId&&existing.TileLocation==tile)
    {existing.Location=loc;existing.modData[ShowcaseReturnDoorKey]="true";return;}
   try
   {
    Furniture door=ItemRegistry.Create<Furniture>("(F)"+ReturnDoorId);
    door.TileLocation=tile;
    door.Location=loc;
    door.modData[ShowcaseReturnDoorKey]="true";
    loc.furniture.Add(door);
    Monitor.Log("Placed the permanent Showcase return door at "+tile,LogLevel.Info);
   }
   catch(Exception ex){Monitor.Log("Couldn't place the permanent Showcase return door: "+ex,LogLevel.Error);}
  }
  // Add one vanilla Text Sign beside each displayed showcase item. Signs are placed only
  // after all display objects have spawned, so they cannot block another display item.
  private void AddItemSigns(GameLocation loc)
  {
   if(!Context.IsMainPlayer)return;

   // Furniture decorations: one descriptive sign for every individual decoration.
   foreach(Furniture furniture in loc.furniture)
   {
    string id=furniture.ItemId;
    if(!id.StartsWith("BentleyPlayz.StardewWinterWonders_",StringComparison.Ordinal))continue;
    string key=id.Substring("BentleyPlayz.StardewWinterWonders_".Length);
    string label=key switch
    {
     "ChristmasTree"=>"Placeable Winter Tree",
     "PresentRed"=>"Placeable Red Present",
     "PresentGreen"=>"Placeable Green Present",
     "PresentBlue"=>"Placeable Blue Present",
     "PartyCrackers"=>"Placeable Party Crackers",
     "GoldStar"=>"Placeable Gold Star",
     "TallCandyCane"=>"Placeable Tall Candy Cane",
     "ShortCandyCane"=>"Placeable Short Candy Cane",
     "GarlandFence"=>"Placeable Garland Fence",
     "GarlandFenceSide"=>"Placeable Garland Fence Side",
     "FeastTableLong"=>"Placeable Feast Table",
     "FestiveRug"=>"Placeable Festive Rug",
     "ChairLeft"=>"Placeable Festive Chair",
     "StumpTable"=>"Placeable Stump Table",
     "ChairRight"=>"Placeable Festive Chair",
     "Igloo"=>"Placeable Igloo",
     "IceSerpent"=>"Placeable Ice Serpent",
     "IceSlime"=>"Placeable Ice Slime",
     "IceCastle"=>"Placeable Ice Castle",
     "SnowmanTopHat"=>"Placeable Top Hat Snowman",
     "SnowmanThin"=>"Placeable Snowman",
     "SnowMound"=>"Placeable Snow Mound",
     "SnowmanGreenHat"=>"Placeable Green Hat Snowman",
     "FrostedTree"=>"Placeable Frosted Tree",
     "FrostedBush"=>"Placeable Frosted Bush",
     "FrostedBushSmall"=>"Placeable Small Frosted Bush",
     "SnowySpringRider"=>"Placeable Snowy Spring Rider",
     "SnowSandbox"=>"Placeable Snow Sandbox",
     _=>"Placeable Winter Wonders Decoration"
    };
    TryPlaceTextSign(loc,furniture.TileLocation,label);
   }

   // Big craftables and mannequins each receive their own label.
   foreach(var pair in new List<KeyValuePair<Vector2,SObject>>(loc.objects.Pairs))
   {
    SObject item=pair.Value;
    if(item is Sign)continue;
    if(item is Fence)continue; // The four fence displays are labelled once each below.
    string label;
    if(item is Mannequin)
      label="Winter Wonders Clothing Mannequin";
    else
    {
      string id=item.QualifiedItemId;
      label=id switch
      {
       "(BC)13"=>"Placeable Winter Wonders Craftable",
       "(BC)HeavyFurnace"=>"Placeable Heavy Furnace",
       "(BC)163"=>"Placeable Winter Wonders Craftable",
       "(BC)130"=>"Placeable Winter Wonders Craftable",
       "(BC)232"=>"Placeable Winter Wonders Craftable",
       "(BC)256"=>"Placeable Winter Wonders Craftable",
       "(BC)BigChest"=>"Placeable Big Chest",
       "(BC)BigStoneChest"=>"Placeable Big Stone Chest",
       "(BC)248"=>"Placeable Winter Wonders Craftable",
       _=>string.Empty
      };
    }
    if(!string.IsNullOrEmpty(label))TryPlaceTextSign(loc,pair.Key,label);
   }

   // One sign per fence-ring display, rather than a sign on every fence tile.
   string[] fenceLabels={"Wood Fence Display","Stone Fence Display","Iron Fence Display","Hardwood Fence Display"};
   int[] fenceCenters={10,29,50,70};
   for(int i=0;i<fenceCenters.Length;i++)
    TryPlaceTextSign(loc,new Vector2(fenceCenters[i],14),fenceLabels[i]);

   TryPlaceTextSign(loc,new Vector2(6,4),"Winter Wonders Silo");
   TryPlaceTextSign(loc,new Vector2(13,4),"Winter Wonders Shipping Bin");
  }

  // Place a persistent vanilla Text Sign on the first available adjacent tile.
  private bool TryPlaceTextSign(GameLocation location,Vector2 itemTile,string text)
  {
   if(!Context.IsMainPlayer||location==null||string.IsNullOrWhiteSpace(text))return false;
   if(text.Length>60)text=text.Substring(0,60);
   Vector2[] offsets={
    new Vector2(1,0),new Vector2(-1,0),new Vector2(0,-1),new Vector2(0,1),
    new Vector2(1,-1),new Vector2(-1,-1),new Vector2(1,1),new Vector2(-1,1),
    new Vector2(2,0),new Vector2(-2,0),new Vector2(0,-2),new Vector2(0,2)
   };
   foreach(Vector2 offset in offsets)
   {
    Vector2 tile=itemTile+offset;
    if(tile.X<0||tile.Y<0||tile.X>=location.Map.Layers[0].LayerWidth||tile.Y>=location.Map.Layers[0].LayerHeight)continue;
    if(location.objects.ContainsKey(tile))continue;
    bool occupiedByFurniture=false;
    foreach(Furniture existingFurniture in location.furniture)
    {
     if(existingFurniture.TileLocation==tile){occupiedByFurniture=true;break;}
    }
    if(occupiedByFurniture)continue;
    bool occupiedByBuilding=false;
    foreach(Building building in location.buildings)
    {
     if(building.occupiesTile(tile)){occupiedByBuilding=true;break;}
    }
    if(occupiedByBuilding)continue;
    try
    {
     Sign sign=new Sign(tile,"TextSign");
     sign.signText.Value=text;
     sign.TileLocation=tile;
     sign.Location=location;
     location.objects.Add(tile,sign);
     return true;
    }
    catch(Exception ex)
    {
     Monitor.Log("Couldn't place showcase sign for '"+text+"': "+ex.Message,LogLevel.Warn);
     return false;
    }
   }
   Monitor.Log("No free adjacent tile for showcase sign: "+text+" at "+itemTile,LogLevel.Warn);
   return false;
  }

  private void AddCraftables(GameLocation loc)
  {
   string[] ids={"13","HeavyFurnace","163","130","232","256","BigChest","BigStoneChest","248"};
   for(int i=0;i<ids.Length;i++){Vector2 tile=new Vector2(8+(i%5)*6,22+(i/5)*3);try{SObject item=ItemRegistry.Create<SObject>("(BC)"+ids[i]);item.TileLocation=tile;item.Location=loc;if(!loc.objects.ContainsKey(tile))loc.objects.Add(tile,item);}catch(Exception ex){Monitor.Log("Big craftable (BC)"+ids[i]+" failed: "+ex.Message,LogLevel.Warn);}}
  }
 }
}