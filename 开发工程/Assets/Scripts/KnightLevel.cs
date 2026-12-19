using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
public partial class KnightLevel : MonoBehaviour {
 [System.Serializable] public struct Platform {public float left,right,top;public Platform(float l,float r,float y){left=l;right=r;top=y;}}
 public Platform[] platforms={
 new Platform(-3,12,0),new Platform(14,25,0),new Platform(29,43,0),new Platform(47,78,0),new Platform(81,94,0),new Platform(98,110,0),new Platform(114,130,0),
 new Platform(5,8,1.45f),new Platform(9,12,2.9f),new Platform(14,17,2.9f),new Platform(18,21,1.45f),
 new Platform(30.5f,33.5f,1.4f),new Platform(35,38,2.8f),new Platform(39.5f,42,4.15f),new Platform(44,46,2.8f),
 new Platform(49,51.5f,1.35f),new Platform(53,55.5f,2.7f),
 new Platform(63,66,1.4f),new Platform(67.5f,70.5f,2.8f),new Platform(72,75,4.2f),new Platform(76.5f,79,2.8f),new Platform(83,85,1.4f),
 new Platform(99,101.5f,1.4f),new Platform(103,106,2.8f),new Platform(108,111,4.2f),new Platform(112.5f,115,2.8f),new Platform(117,119.5f,1.4f)};
 [System.Serializable] public struct CoinSpot {public float x,y;public bool bonus;public CoinSpot(float xx,float yy,bool b=false){x=xx;y=yy;bonus=b;}}
 // A small collection study in the opening section: 6 guide coins and 8 upper-route bonuses.
 public CoinSpot[] coinLayout={
 new CoinSpot(2,.85f),new CoinSpot(4,.85f),new CoinSpot(10.2f,.85f),new CoinSpot(15.8f,.85f),new CoinSpot(17.8f,.85f),new CoinSpot(22.5f,.85f),
 new CoinSpot(6.6f,2.3f,true),new CoinSpot(7.5f,2.3f,true),new CoinSpot(10.3f,3.75f,true),new CoinSpot(11.4f,3.75f,true),
 new CoinSpot(15.1f,3.75f,true),new CoinSpot(16.3f,3.75f,true),new CoinSpot(19.2f,2.3f,true),new CoinSpot(20.3f,2.3f,true),new CoinSpot(80.5f,-14.35f,true),new CoinSpot(90.5f,-13.15f,true),new CoinSpot(104,-15.75f,true)};
 class Foe {
  public float x,home,y,left,right,t;
  public int hp=60,maxHP=60,face=-1,state,mapDamage=-1;
  public Transform root,warning;
  public Animator anim;
  public bool ramHit,exitGuard;
  public R07View r07;
  public int bossMove,bossMeleeCycle,bossRangedCycle,bossGroundCycle,bossGroupRemaining,bossGroupsUntilUltimate,bossHits,bossSurfaceHits;
  public float bossHitRemaining;
  public int bossHitDirection;
  public float bossOrigin,bossOriginY,bossPoseTime,beamTargetX,bossRamTargetX,bossNextTrail,bossWindCrystalX,bossRiftCooldown;
  public Vector2 beamExtras,beamWanderVelocity,beamWanderUntil,bossShotPosition,bossShotVelocity,bossRiftLanding;
  public bool beamSplit,bossWalking,bossCancelled,bossShotActive,bossHalfHealthUltimateUsed,bossSweepCrystals;
 }
 List<Foe> foes=new List<Foe>(); List<Transform> gates=new List<Transform>(),beacons=new List<Transform>();
 public float speed=5.2f,jumpSpeed=11.5f,gravity=24;
 float x=0,y=0,vy=0,roll=-1,atk=-1,inv=0,coyote=0,buffer=0,clock=0;
 int face=1,hp=100,checkpoint=0,furthestCheckpoint=0,combo=0,falls=0,kills=0; bool grounded=true,started,won,paused;
 SpriteRenderer hero;Animator heroAnim;string animState="";Font font;float accumulator;float inputMove;bool jumpPressed,rollPressed,attackPressed,jumpHeld,interactPressed;string message="高低两路均可前进；红色预兆后闪避，敌人恢复时反击。";
 float[] checkpointX={0,23,40,62,91,108,125};
 float previousX,previousY; Camera cam;
 bool doorOpen; float doorEffect; int ramMisses,ramImpacts;
 readonly List<Transform> doorPlanks=new List<Transform>(); Transform baitMark,doorSignal;
 const float RamDoorX=24, RamSpeed=9.5f, RamWindup=1.05f;
 // One monotonic quest state per run: 0=key at end, 1=carried, 2=delivered.
 int relayStage,corePickups,relayDeliveries,passedChecks,failedChecks;
 bool hiddenRouteVisited;float relayFeedback;
 const float RelayX=68.8f,CoreX=125.7f,FinalGateX=127.3f;
 Transform relayScreen,finalGate,keyWorld,keyCarried;
 readonly List<Transform> hiddenVisuals=new List<Transform>();
 Platform[] lowerPlatforms=System.Array.Empty<Platform>(); // Collision cache comes from authored WhiteboxPlatform modules.
 bool bossEngaged;Transform bossGate;
 bool inLower,shaftCommitted,lowerCheckpointLit,lowerCleared,storyItemOwned,lowerPrepared;
 float lowerEntryX=72,lowerCheckpointX=103,lowerStoryX=153,lowerReturnX=156;int storyPickups;
 Transform storyVisual,storyCarried;CombatTuning tuning;bool showHitboxes;readonly HashSet<Foe> swingHits=new HashSet<Foe>();
 readonly List<WhiteboxPlatform> lowerModules=new List<WhiteboxPlatform>();
 float lowerRespawnX=72,transitionFade;int lowerEntries,lowerDeaths;
 readonly List<Foe> lowerFoes=new List<Foe>();readonly List<Transform> hatchVisuals=new List<Transform>();
 string RootPath {get{return Application.dataPath+"/../../";}}
 Material Mat(Color c){var m=new Material(Resources.Load<Material>("Block"));m.color=c;return m;}
 Transform Box(string name,Vector3 pos,Vector3 size,Color c){var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;Destroy(o.GetComponent<BoxCollider>());o.transform.position=pos;o.transform.localScale=size;o.GetComponent<Renderer>().sharedMaterial=Mat(c);return o.transform;}
 void Start(){
  tuning=Resources.Load<CombatTuning>("CombatTuning");if(tuning==null)tuning=ScriptableObject.CreateInstance<CombatTuning>();speed=tuning.walkSpeed;jumpSpeed=tuning.jumpVelocity;gravity=tuning.gravity;
  var args=System.Environment.GetCommandLineArgs();
  bool HasFlag(string flag) => System.Array.IndexOf(args,flag)>=0;
  bool checkCamera=HasFlag("-camera-probe"),checkBoss=HasFlag("-verify-boss");
  bool checkLift=HasFlag("-verify-lift"),checkSpikes=HasFlag("-verify-spikes");
  bool routeCheck=HasFlag("-verify-level")||checkCamera||checkBoss||checkLift||checkSpikes;
  if (!Application.isBatchMode || !routeCheck)
  {
   // A window always shows the current game, even when an older test shortcut is used.
   if (routeCheck)
   {
    Debug.Log("Running the seven-stage equivalent. Use -batchmode for historical simulation checks.");
    args = new[] { checkBoss ? "-verify-r07" : "-verify-seven" };
   }
   StartSeven(args);
   return;
  }
  StartRouteSimulation(checkSpikes, checkLift, checkBoss, checkCamera);
 }

 // The historical control-driven checks still exercise the shared lift, boss and trap modules.
 // Only batch runs can instantiate this fixture. It has no camera output, menu or player input.
 void StartRouteSimulation(bool checkSpikes, bool checkLift, bool checkBoss, bool checkCamera)
 {
  Time.timeScale=1;
  cam=Camera.main;
  cam.enabled=false;
  cam.orthographicSize=5.625f;
  // Chunk data above is the editable map. Thin platforms are one-way from below.
  foreach(var p in platforms){
   if(p.left==47&&p.right==78){BuildSurface(new Platform(47,71,0));BuildSurface(new Platform(74,78,0));
    hatchVisuals.Add(Box("Closed hidden hatch",new Vector3(72.5f,-.22f,0),new Vector3(3,.44f,2.4f),new Color(.24f,.31f,.38f)));
    hatchVisuals.Add(Box("Hatch closed edge",new Vector3(72.5f,-.015f,-.02f),new Vector3(3,.04f,2.45f),new Color(.48f,.58f,.64f)));
   }else BuildSurface(p);
  }
  for(int i=0;i<checkpointX.Length;i++){float xx=checkpointX[i];beacons.Add(Box("Checkpoint "+i,new Vector3(xx,2,1),new Vector3(.15f,4,.15f),new Color(.22f,.55f,.58f)));}
  float[] homes={19.5f,37.5f,56.5f,87,104,121};float[] ls={15,30,48,82,99,115};float[] rs={23.25f,40.5f,59.5f,90,107,124};float[] gs={24,41.5f,60.5f,92,109,126};
  for(int i=0;i<homes.Length;i++){var e=new Foe{x=homes[i],home=homes[i],left=ls[i],right=rs[i]};e.root=Instantiate(Resources.Load<GameObject>("Enemy")).transform;e.anim=e.root.GetComponentInChildren<Animator>();e.warning=Box("Enemy telegraph",Vector3.zero,new Vector3(2.7f,.05f,1.3f),new Color(.9f,.2f,.12f));e.hp=e.maxHP=tuning.enemyHP;foes.Add(e);gates.Add(Box("Encounter gate "+i,new Vector3(gs[i],2.5f,0),new Vector3(.16f,5,2),new Color(.8f,.43f,.2f)));}
  // The first exit is a physical ram door; remaining encounter gates keep their original rules.
  gates[0].GetComponent<Renderer>().enabled=false;
  for(int i=0;i<4;i++)doorPlanks.Add(Box("Ram door / breakable plank "+i,new Vector3(RamDoorX,.55f+i*1.1f,-1.55f),new Vector3(.62f,1.03f,.28f),new Color(.64f,.34f,.15f)));
  baitMark=Box("Bait position / stand before door",new Vector3(22.9f,.035f,-1.6f),new Vector3(1.1f,.05f,.65f),new Color(.95f,.69f,.2f));
  doorSignal=Box("Ram door status",new Vector3(RamDoorX,.04f,-1.6f),new Vector3(1.25f,.06f,.8f),new Color(.9f,.45f,.12f));
  foreach(var spot in coinLayout)AddWorldCoin(spot);
  Box("Exit frame",new Vector3(128,1.6f,.6f),new Vector3(.3f,3.2f,.5f),new Color(.35f,.9f,.62f));
  Box("Exit top",new Vector3(127.3f,3.2f,.6f),new Vector3(1.7f,.2f,.5f),new Color(.35f,.9f,.62f));
  finalGate=Box("Final locked door / return-to-relay",new Vector3(FinalGateX,1.6f,-1.85f),new Vector3(1.0f,3.2f,.4f),new Color(.8f,.24f,.17f));
  keyWorld=Box("Signal key / found at end",new Vector3(CoreX,.95f,-2.1f),new Vector3(.4f,.58f,.2f),new Color(.2f,.9f,1));
  keyCarried=Box("Carried signal key",Vector3.zero,new Vector3(.24f,.36f,.15f),new Color(.2f,.9f,1));
  Box("Middle relay console",new Vector3(RelayX,.65f,-1.9f),new Vector3(.75f,1.3f,.5f),new Color(.22f,.28f,.34f));
  relayScreen=Box("Relay screen",new Vector3(RelayX,.9f,-2.2f),new Vector3(.5f,.42f,.06f),new Color(.8f,.45f,.1f));
  hiddenVisuals.Add(Box("Safe shaft left guide",new Vector3(71,-1.5f,-1.4f),new Vector3(.08f,3,.08f),new Color(.5f,.9f,1)));
  hiddenVisuals.Add(Box("Safe shaft right guide",new Vector3(74,-1.5f,-1.4f),new Vector3(.08f,3,.08f),new Color(.5f,.9f,1)));
  if(!SceneManager.GetSceneByName("LowerPassage").isLoaded)SceneManager.LoadScene("LowerPassage",LoadSceneMode.Additive);
  // Sparse background columns make depth visible without obstructing platform edges.
  for(int i=0;i<35;i++)Box("Background pylon",new Vector3(i*4-3,-1,4),new Vector3(.6f,5+(i%3)*.4f,1),new Color(.06f,.09f,.12f));
  var player=Instantiate(Resources.Load<GameObject>("Knight"));hero=player.GetComponent<SpriteRenderer>();heroAnim=player.GetComponent<Animator>();hero.sortingOrder=10;
  heroAnim.cullingMode=AnimatorCullingMode.AlwaysAnimate;
  PrepareSpikes();ResetAll();
  if (checkSpikes) StartCoroutine(VerifySpikes());
  else if (checkLift) StartCoroutine(VerifyLift());
  else if (checkBoss) StartCoroutine(VerifyBoss());
  else if (checkCamera) StartCoroutine(VerifyCamera());
  else StartCoroutine(VerifyLevel());
 }
 void BuildSurface(Platform p){
  bool upper=p.top>0;Box(upper?"Upper route / one-way":"Ground island",new Vector3((p.left+p.right)/2,p.top-.22f,0),new Vector3(p.right-p.left,.44f,2.4f),upper?new Color(.29f,.43f,.49f):new Color(.24f,.31f,.38f));
  Box("Landing edge",new Vector3((p.left+p.right)/2,p.top-.015f,-.02f),new Vector3(p.right-p.left,.04f,2.45f),upper?new Color(.58f,.8f,.74f):new Color(.48f,.58f,.64f));
 }
 void PrepareLower(){
  if(lowerPrepared)return;
  var scene=SceneManager.GetSceneByName("LowerPassage");if(!scene.isLoaded)return;
  foreach(var root in scene.GetRootGameObjects()){
   lowerModules.AddRange(root.GetComponentsInChildren<WhiteboxPlatform>(true));
   foreach(var marker in root.GetComponentsInChildren<WhiteboxMarker>(true)){
    if(marker.role==WhiteboxMarker.Role.Entry)lowerEntryX=marker.transform.position.x;
    if(marker.role==WhiteboxMarker.Role.Checkpoint)lowerCheckpointX=marker.transform.position.x;
    if(marker.role==WhiteboxMarker.Role.StoryItem){lowerStoryX=marker.transform.position.x;}
    if(marker.role==WhiteboxMarker.Role.ReturnExit){lowerReturnX=marker.transform.position.x;}
   }
   foreach(var spawn in root.GetComponentsInChildren<WhiteboxEncounter>(true)){
    var pos=spawn.transform.position;var foe=new Foe{x=pos.x,home=pos.x,y=pos.y,left=pos.x-spawn.patrolHalfWidth,right=pos.x+spawn.patrolHalfWidth,exitGuard=spawn.exitGuard};foe.hp=foe.maxHP=spawn.exitGuard?tuning.bossHP:tuning.enemyHP;
    if (foe.exitGuard) { foe.r07 = new R07View(spawn.transform); foe.root = foe.r07.Root; }
    else { var prefab = spawn.enemyPrefab != null ? spawn.enemyPrefab : Resources.Load<GameObject>("Enemy");
     foe.root = Instantiate(prefab, spawn.transform).transform; foe.anim = foe.root.GetComponentInChildren<Animator>(); }
    foe.warning=Box("Lower enemy telegraph",Vector3.zero,new Vector3(2.7f,.05f,1.3f),new Color(.9f,.2f,.12f));
    SceneManager.MoveGameObjectToScene(foe.warning.gameObject,scene);lowerFoes.Add(foe);
   }
  }
  storyVisual=Box("剧情道具 / 旧日记录匣",new Vector3(lowerStoryX,-17.1f,-2.2f),new Vector3(.55f,.45f,.25f),new Color(1,.8f,.25f));
  storyCarried=Box("Carried story archive",Vector3.zero,new Vector3(.26f,.23f,.15f),new Color(1,.8f,.25f));
  bossGate=Box("Boss arena seal",new Vector3(118,-14,0),new Vector3(.15f,8,.2f),new Color(1,.3f,.15f));
  lowerPrepared=true;PrepareLift();RefreshLowerSurfaces();
 }
 void RefreshLowerSurfaces(){
  var list=new List<Platform>();foreach(var module in lowerModules){bool on=!module.shortcutOnly;module.gameObject.SetActive(on);if(on)list.Add(module.Surface);}lowerPlatforms=list.ToArray();
 }
 void CollectStoryItem(){
  if(!inLower||storyItemOwned||!lowerCleared||Mathf.Abs(x-lowerStoryX)>.75f||Mathf.Abs(y+18)>.8f)return;
  storyItemOwned=true;storyPickups++;lowerRespawnX=lowerStoryX;
  message="获得剧情道具：旧日记录匣 ×1。到末端蓝色出口按 E 返回上层。";
  Debug.Log("STORY_ITEM_PICKED count="+storyPickups);
 }
 void UseLowerInteraction(){LeaveLower();}
 void EnterLower(){
  PrepareLower();inLower=true;shaftCommitted=false;lowerEntries++;x=lowerEntryX;y=-14;vy=-4;grounded=false;roll=atk=-1;transitionFade=.35f;SyncPresentation();
  var scene=SceneManager.GetSceneByName("LowerPassage");
  if(scene.isLoaded)Debug.Log("LOWER_SCENE_READY modules="+lowerModules.Count);
  message="安全落地：低路战斗，高路探索；末端多层Boss场取记录匣，蓝色出口按E返回。";
  Debug.Log("LOWER_ENTER safe=true hp="+hp+" falls="+falls);
 }
 void LeaveLower(){
  if(Mathf.Abs(x-lowerReturnX)>1.3f||Mathf.Abs(y+18)>.8f){message="到地下末端156米蓝色出口旁按 E 返回上层。";return;}
  if(!storyItemOwned){message="先击败末端守卫，并靠近金色记录匣取得剧情道具，再返回。";return;}
  ClearR07PlayerReaction();inLower=false;hiddenRouteVisited=true;x=75.2f;y=0;vy=0;grounded=true;roll=atk=-1;transitionFade=.35f;SyncPresentation();
  message="携带旧日记录匣返回上层，终点门仍开启，继续向右。";Debug.Log("STORY_RETURN_SURFACE");
 }
 void Play(string state){if(animState==state)return;animState=state;heroAnim.Play(state,0,0);}
 void ResetAll(){spikeTime=0;spikeHitCycle=-1;liftTime=0;liftCrossed=false;if(lift!=null){var lp=lift.transform.position;lp.y=lift.bottom;lift.transform.position=lp;}bossEngaged=false;x=0;y=0;vy=0;hp=tuning.playerHP;roll=atk=-1;inv=0;checkpoint=0;furthestCheckpoint=0;kills=0;falls=0;won=false;paused=false;face=1;grounded=true;coyote=buffer=0;started=true;Time.timeScale=1;doorOpen=false;doorEffect=0;ramMisses=ramImpacts=0;relayStage=corePickups=relayDeliveries=0;inLower=shaftCommitted=lowerCheckpointLit=lowerCleared=false;storyItemOwned=false;storyPickups=0;lowerRespawnX=lowerEntryX;if(lowerPrepared)RefreshLowerSurfaces();lowerEntries=lowerDeaths=0;transitionFade=0;foreach(var e in lowerFoes){e.hp=e.maxHP;e.x=e.home;if(e.exitGuard){e.y=-18;ResetR07(e);}e.state=0;e.t=0;e.anim?.Play("Idle",0,0);}hiddenRouteVisited=false;relayFeedback=0;coinsTaken=0;coinFeedback=0;ClearCoinBursts();foreach(var coin in coins){coin.taken=false;coin.shape.gameObject.SetActive(true);}SyncPresentation();
  ClearR07PlayerReaction();foreach(var e in foes){e.x=e.home;e.y=0;e.hp=e.maxHP;e.state=0;e.t=0;e.anim.Play("Idle",0,0);}message="第一道木门：到金色站位，引守卫朝门蓄力，再跳开或 J 翻滚。"; }
 void Respawn(){
  ClearR07PlayerReaction();
  if(inLower){bossEngaged=false;falls++;lowerDeaths++;shaftCommitted=false;x=lowerRespawnX;y=-18;vy=0;hp=tuning.playerHP;roll=atk=-1;inv=1.2f;grounded=true;coyote=buffer=0;SyncPresentation();
   foreach(var e in lowerFoes)if(e.hp>0){e.x=e.home;if(e.exitGuard){e.y=-18;ResetR07(e);}e.hp=e.maxHP;e.state=0;e.t=0;e.anim?.Play("Idle",0,0);}
   message="回到下层检查点，钥匙交付、终门与上层进度保持不变。";Debug.Log("LOWER_RESPAWN x="+x);return;
  }
  shaftCommitted=false;falls++;x=checkpointX[checkpoint];y=0;vy=0;hp=tuning.playerHP;roll=atk=-1;inv=1.2f;grounded=true;coyote=buffer=0;SyncPresentation();
  foreach(var e in foes)if(e.hp>0||(!doorOpen&&e==foes[0])){e.x=e.home;if(e.exitGuard){e.y=-18;ResetR07(e);}e.hp=e.maxHP;e.state=0;e.t=0;e.anim?.Play("Idle",0,0);}
  message="回到检查点 "+checkpoint+"，生命已恢复。";Debug.Log("RESPAWN checkpoint="+checkpoint+" x="+x); }
 Rect PlayerBody() => PlayerBodyAt(x, y, sevenActive && sevenLow);
 Rect PlayerBodyAt(float px, float py, bool low) => new Rect(px - tuning.playerHalfWidth, py + tuning.playerBodyBottom,
     tuning.playerHalfWidth * 2, low ? SevenLowHeight : tuning.playerBodyHeight);
 Rect EnemyBody(Foe e){return e.exitGuard ? BossLocalBox(e, -.48f, .70f, .06f, 2.56f) :
  new Rect(e.x-tuning.enemyHalfWidth,e.y+tuning.enemyBodyBottom,tuning.enemyHalfWidth*2,tuning.enemyBodyHeight);}
    Rect PlayerAttack()
    {
        float postureScale = sevenActive && sevenLow ? SevenLowHeight / tuning.playerBodyHeight : 1f;
        float left = face > 0 ? x + tuning.attackNear : x - tuning.attackReach;
        return new Rect(left, y + tuning.attackBottom * postureScale,
            tuning.attackReach - tuning.attackNear, tuning.attackHeight * postureScale);
    }
 Rect EnemyAttack(Foe e){return new Rect(e.face>0?e.x+tuning.enemyAttackNear:e.x-tuning.enemyAttackReach,e.y+tuning.enemyAttackBottom,tuning.enemyAttackReach-tuning.enemyAttackNear,tuning.enemyAttackHeight);}
 bool PlayerOverlaps(Foe e)
 {
     Rect body = EnemyBody(e);
     return PlayerBody().Overlaps(body) || (e.x - x) * face >= 0 && PlayerAttack().Overlaps(body);
 }
 bool EnemyOverlaps(Foe e){return (x-e.x)*e.face>=0&&EnemyAttack(e).Overlaps(PlayerBody());}
 bool DodgeInvulnerable() => roll >= tuning.dodgeInvStart && roll <= tuning.dodgeInvEnd;
    bool EvadeContact()
    {
        if (!DodgeInvulnerable()) return false;
        if (sevenActive) SevenMessage("閃避成功 · 免傷", SevenNotice.Evade);
        return true;
    }

    int ApplyPlayerDamage(int amount, bool fromEnemy = false, bool sustained = false)
    {
        if (sevenActive && !sustained)
            amount = sevenDifficulty switch
            {
                SevenDifficulty.Easy => (amount + 1) / 2,
                SevenDifficulty.Nightmare => amount + (amount + 1) / 2,
                _ => amount
            };
        int before = hp;
        hp = Mathf.Max(0, hp - amount);
        if (sevenActive && hp < before) sevenHudHurtTime = SevenHudHurtDuration;
        if (sustained) return amount;
        inv = tuning.hitInvulnerability;
        if (sevenActive && hp < before)
        {
            BeginSevenHurt();
            if (fromEnemy) MaybeTeachSevenHealing();
        }
        return amount;
    }

 void Damage(Foe e,bool ram=false){
  if(inv>0)return;
  if(ram){if(!new Rect(x-tuning.playerHalfWidth,y+tuning.playerBodyBottom,tuning.playerHalfWidth*2,tuning.playerBodyHeight).Overlaps(new Rect(x-1,e.y+.1f,2,1.8f)))return;}
  else if(!EnemyOverlaps(e))return;
  if(EvadeContact())return;
  int amount=e.mapDamage>=0?e.mapDamage:ram?tuning.ramDamage:tuning.enemyDamage;
  amount=ApplyPlayerDamage(amount, fromEnemy: true);message="受伤 -"+amount+"，生命 "+hp+"/"+tuning.playerHP;Debug.Log("HERO_HIT damage="+amount+" hp="+hp);
  if(hp<=0&&!sevenActive){Play("Death");message="倒下了。Enter 检查点复活，R 全关重开。";}
 }
 void AttackHit(){
  if(atk<tuning.attackWindup||atk>tuning.attackActiveEnd)return;
  foreach(var e in inLower?lowerFoes:foes){
   if(e.hp<=0||BossIsIntangible(e)||swingHits.Contains(e)||!PlayerOverlaps(e))continue;
   swingHits.Add(e);bool counter=e.state==3;int amount=combo==3?tuning.thirdAttackDamage:tuning.attackDamage;if(counter)amount=Mathf.RoundToInt(amount*tuning.counterMultiplier);
   amount=ApplyFoeHealthDamage(e,amount);message=(counter?"反击":"剑击")+" -"+amount+"，敌人 "+e.hp+"/"+e.maxHP;Debug.Log("PLAYER_HIT_DAMAGE "+amount+" enemyHp="+e.hp);
   if(e.hp<=0){
    e.t=0;if(e.exitGuard)BeginR07Defeat(e);else e.anim.CrossFadeInFixedTime("Fall",.1f);
    if(e==foes[0]&&!doorOpen){e.state=5;message="守门者会重新起身，木门仍需扑击撞开。";}
    else{e.state=4;if(inLower){if(e.exitGuard)lowerCleared=true;message=e.exitGuard?"守卫倒下，末端记录匣已解封。":"敌人倒下，继续探索。";}else kills++;}
   }
  }
 }
 void Tick(float dt,float move,bool jump,bool held,bool dodge,bool attack,bool interact=false){
  if(r07LegacyHitStop>0){if(!paused)r07LegacyHitStop=r07LegacyHitStop<=dt+.0001f?0:r07LegacyHitStop-dt;return;}
  if(started && !paused && hp>0 && R07PhaseLocked){
   atk=roll=-1;buffer=0;previousX=x;previousY=y;
   TickBoss(r07PhaseActor,dt);return;
  }
  clock+=dt;transitionFade=Mathf.Max(0,transitionFade-dt);if(!paused)relayFeedback=Mathf.Max(0,relayFeedback-dt);inv=Mathf.Max(0,inv-dt);if(!paused)coinFeedback=Mathf.Max(0,coinFeedback-dt);if(doorOpen&&!paused)doorEffect=Mathf.Min(1,doorEffect+dt);
  if(!started||won||hp<=0||paused)return;previousX=x;previousY=y;TickLift(dt);TickCoinBursts(dt);
  r07ShakeRemaining=Mathf.Max(0,r07ShakeRemaining-dt);
  bool knocked=R07KnockbackActive;
  bool recovering=r07WallRecovery!=R07WallRecovery.None;
  if(knocked||R07ControlLocked){move=0;held=true;jump=dodge=attack=interact=false;}
  if(jump)buffer=.14f;else buffer=Mathf.Max(0,buffer-dt);
  coyote=grounded?.12f:Mathf.Max(0,coyote-dt);
  if(Mathf.Abs(move)>.05f&&roll<0){face=move>0?1:-1;}
  if(dodge&&roll<0&&atk<0){roll=0;message="翻滚避开，留意前面的落点。";Debug.Log("ROLL_STARTED");}
  if(attack&&atk<0&&roll<0){atk=0;swingHits.Clear();combo=combo%3+1;}
  if(buffer>0&&coyote>0&&roll<0){vy=jumpSpeed;grounded=false;coyote=buffer=0;Debug.Log("JUMP_STARTED");}
  float dx=knocked?R07KnockbackTravel(dt):(roll>=0?face*tuning.dodgeSpeed:move*speed)*dt;
  x=Mathf.Clamp(x+dx,inLower?69:-1.5f,inLower?158:129);
  if(roll>=0){roll+=dt;if(roll>=tuning.dodgeDuration)roll=-1;}
  if(atk>=0){atk+=dt;if(atk>=tuning.attackWindup&&atk<=tuning.attackActiveEnd)AttackHit();if(atk>(combo==3?tuning.thirdAttackDuration:tuning.attackDuration))atk=-1;}
  // Each uncleared arena exit is a full-height gate, so upper routes cannot bypass encounters.
  for(int i=0;!inLower&&i<foes.Count;i++)if((i==0?!doorOpen:foes[i].hp>0)&&x>gates[i].position.x-.5f&&x<gates[i].position.x+1){x=gates[i].position.x-.5f;}
  if(!inLower&&relayStage<2&&x>FinalGateX-.85f)x=FinalGateX-.85f;
  float oldY=y;vy-=gravity*dt*(vy>0&&!held?1.8f:1);vy=Mathf.Max(vy,-20);y+=vy*dt;grounded=false;
  if(vy<=0)foreach(var p in inLower?lowerPlatforms:platforms){
   if(!inLower&&relayStage==2&&p.left==47&&p.right==78&&x>71&&x<74)continue;
   if(x>p.left-.22f&&x<p.right+.22f&&oldY>=p.top-.03f&&y<=p.top){y=p.top;vy=0;grounded=true;break;}
  }
  if(!inLower&&relayStage==2&&x>71&&x<74&&y<-.35f&&vy<0)shaftCommitted=true;
  if(!inLower&&shaftCommitted&&y<-2){EnterLower();return;}
  if(y<(inLower?-24:-6)){Debug.Log("FALL_POS x="+x+" y="+y+" lift="+(lift==null?999:lift.transform.position.y));Respawn();return;}
  TickSpikes(dt);if(hp<=0)return;
  LiftWall();
  if(inLower&&bossEngaged&&!lowerCleared)x=Mathf.Clamp(x,118.5f,157.5f);
  if(knocked)FinishR07Knockback();
  if(recovering)TickR07WallRecovery(dt);
  FinishR07AxeLaunch();
  CollectCoins();
  if(inLower){
   if(x>=lowerCheckpointX&&!lowerCheckpointLit){lowerCheckpointLit=true;lowerRespawnX=lowerCheckpointX;message="下层中途检查点已启用。";Debug.Log("LOWER_CHECKPOINT");}
   CollectStoryItem();
   if(interact)UseLowerInteraction();
  }else{
   CollectRelayKey();if(interact)UseRelay();
  }
  for(int i=1;!inLower&&i<checkpointX.Length;i++)if(checkpoint!=i&&Mathf.Abs(x-checkpointX[i])<.7f&&kills>=i){
   bool firstVisit=i>furthestCheckpoint;checkpoint=i;furthestCheckpoint=Mathf.Max(furthestCheckpoint,i);
   if(firstVisit)hp=tuning.playerHP;
   message=firstVisit?"检查点 "+i+" 已点亮，生命恢复。":"复活点已切换到 "+Mathf.RoundToInt(checkpointX[i])+" 米。";
   Debug.Log("CHECKPOINT "+checkpoint+" firstVisit="+firstVisit);
  }
  foreach(var e in inLower?lowerFoes:foes){
   if(!inLower&&e==foes[0]&&!doorOpen){TickRamGuard(e,dt);continue;}
   if(inLower&&e.exitGuard){TickBoss(e,dt);continue;}
   if(e.hp<=0)continue;
   float dist=Mathf.Abs(e.x-x);if(dist>9)continue;e.t+=dt;
   if(e.state==0){
    e.face=x>e.x?1:-1;
    if(dist>1.65f){e.x=Mathf.Clamp(e.x+e.face*tuning.enemyChase*dt,e.left,e.right);if(e.anim.GetCurrentAnimatorStateInfo(0).IsName("Idle"))e.anim.CrossFadeInFixedTime("Walk",.1f);}
    else if(Mathf.Abs(y-e.y)<1.1f){e.state=1;e.t=0;e.anim.CrossFadeInFixedTime("Idle",.1f);message="红色预兆！J 翻滚或跳离攻击范围。";}
   }else if(e.state==1&&e.t>=tuning.enemyWindup){e.state=2;e.t=0;e.ramHit=false;e.anim.CrossFadeInFixedTime("Attack",.08f);}
   else if(e.state==2){
    if(!e.ramHit&&e.t<=tuning.enemyActive&&EnemyOverlaps(e)){e.ramHit=true;Damage(e);}
    if(e.t>=tuning.enemyActive){e.state=3;e.t=0;}
   }else if(e.state==3&&e.t>=tuning.enemyRecovery){e.state=0;e.t=0;e.anim.CrossFadeInFixedTime("Walk",.1f);}

  }
  if(!inLower&&x>=128&&kills==6&&relayStage==2){won=true;message="抵达出口！全关卡完成。R 从头再挑战。";Debug.Log("LEVEL_COMPLETE checkpoints="+checkpoint+" kills="+kills);}
 }
 int LowerCoinsCollected(){int n=0;foreach(var coin in coins)if(coin.taken&&coin.spot.y<0)n++;return n;}
 bool CoinStateConsistent(){
  int n=0;foreach(var coin in coins){if(coin.taken)n++;if(coin.shape.gameObject.activeSelf==coin.taken)return false;}return n==coinsTaken;
 }
 void CollectRelayKey(){
  if(relayStage!=0||Mathf.Abs(x-CoreX)>.55f||y>.8f)return;
  relayStage=1;corePickups++;relayFeedback=2;
  message="拿到信号钥匙！带它返回 69 米的中继台，按 E 打开终点门并显现隐径。";
  Debug.Log("RELAY_KEY_PICKED x="+x+" count="+corePickups);
 }
 void UseRelay(){
  if(Mathf.Abs(x-RelayX)>1.25f||Mathf.Abs(y)>.75f){message="请回到 69 米中继台旁的地面，再按 E 交付。";return;}
  if(relayStage==0){message="中继台缺少信号钥匙。钥匙在终点锁门旁，拿到后返回这里按 E。";return;}
  if(relayStage==2){message="钥匙已经交付：终点门保持打开，下层入口已显露，不会重复领取或计数。";return;}
  relayStage=2;relayDeliveries++;relayFeedback=3;checkpoint=3;furthestCheckpoint=Mathf.Max(furthestCheckpoint,3);
  message="交付完成！终点门已打开，72米安全缺口已显露。跳下可进入下层关卡，再从下层出口返回。";
  Debug.Log("RELAY_DELIVERED count="+relayDeliveries+" lowerLevel=LowerPassage");
 }
 void OpenRamDoor(Foe e){
  if(doorOpen)return;
  doorOpen=true;doorEffect=0;ramImpacts++;e.hp=0;e.state=4;e.t=0;kills++;
  e.anim.CrossFadeInFixedTime("Fall",.08f);
  message="轰！木门撞开了，守卫倒地。向右通过，检查点会保留开门状态。";
  Debug.Log("RAM_DOOR_OPEN enemyX="+e.x+" impacts="+ramImpacts+" kills="+kills);
 }
 void RamMiss(Foe e){
  e.state=3;e.t=0;ramMisses++;e.anim.CrossFadeInFixedTime("Idle",.1f);
  message="它扑空了，还能再引一次：站到门左的金色位置，等它朝右蓄力后闪开。";
  Debug.Log("RAM_MISSED retry="+ramMisses);
 }
 void TickRamGuard(Foe e,float dt){
  e.t+=dt;
  if(e.state==5){
   if(e.t>=2){e.hp=e.maxHP;e.state=0;e.t=0;e.anim.CrossFadeInFixedTime("Idle",.12f);message="守门者爬起来了，再诱它朝木门扑击。";Debug.Log("RAM_GUARD_RECOVERED");}
   return;
  }
  if(e.hp<=0)return;
  if(e.state==0){
   if(Mathf.Abs(x-e.x)>10)return;
   e.face=x>=e.x?1:-1;
   if(Mathf.Abs(x-e.x)>4.2f||Mathf.Abs(y-e.y)>1.1f){
    e.x=Mathf.Clamp(e.x+e.face*1.65f*dt,e.left,e.right);
    if(!e.anim.GetCurrentAnimatorStateInfo(0).IsName("Walk"))e.anim.CrossFadeInFixedTime("Walk",.1f);
   }else{
    // Lock direction now: dodging behind the guard will not retarget the charge.
    e.state=1;e.t=0;e.ramHit=false;e.anim.CrossFadeInFixedTime("Idle",.1f);
    message=e.face>0?"守卫朝门蓄力：先等地面闪红，再 A+J 向左翻滚，或 Space 跳开。":"它朝左蓄力了。绕到它右侧的金色站位，再引一次。";
    Debug.Log("RAM_WINDUP lockedDirection="+e.face+" heroX="+x+" enemyX="+e.x);
   }
  }else if(e.state==1){
   if(e.face>0&&e.t>=.7f)message="现在闪开！按住 A 再按 J 向左翻滚，或 Space 原地跳过扑击。";
   if(e.t>=RamWindup){e.state=2;e.t=0;e.anim.CrossFadeInFixedTime("Attack",.06f);Debug.Log("RAM_LAUNCHED direction="+e.face);}
  }else if(e.state==2){
   float oldX=e.x;e.x+=e.face*RamSpeed*dt;
   // Swept leading-edge crossing, rather than a proximity or player-position trigger.
   float doorLeft=RamDoorX-.31f;
   bool hitDoor=e.face>0&&oldX+.4f<doorLeft&&e.x+.4f>=doorLeft&&Mathf.Abs(e.y)<.5f;
   if(hitDoor){e.x=doorLeft-.4f;OpenRamDoor(e);return;}
   float sweptLeft=Mathf.Min(oldX,e.x)-.65f,sweptRight=Mathf.Max(oldX,e.x)+.65f;
   if(!e.ramHit&&x>sweptLeft&&x<sweptRight){e.ramHit=true;Damage(e,true);}
   if(e.t>=.76f||e.x<e.left){e.x=Mathf.Max(e.left,e.x);RamMiss(e);}
  }else if(e.state==3&&e.t>=1.1f){e.state=0;e.t=0;e.anim.CrossFadeInFixedTime("Walk",.1f);}
 }
 void Visual(float dt){
  VisualSpikes();
  heroAnim.speed=paused||R07PhaseLocked||r07LegacyHitStop>0?0:1;foreach(var e in AllFoes()){if(e.exitGuard){PresentR07(e);continue;}e.anim.speed=heroAnim.speed;e.root.position=new Vector3(e.x,e.y,-1.65f);e.root.rotation=Quaternion.Euler(0,e.face>0?90:-90,0);e.warning.gameObject.SetActive(e.hp>0&&(e.state==1||e.state==2));e.warning.position=new Vector3(e.x+e.face*1.15f,e.y+.035f,-.2f);}
  for(int i=0;i<gates.Count;i++)gates[i].gameObject.SetActive(i==0?!doorOpen:foes[i].hp>0);
  for(int i=0;i<doorPlanks.Count;i++){
   var plank=doorPlanks[i];plank.gameObject.SetActive(!doorOpen||doorEffect<.85f);
   float f=doorOpen?doorEffect:0;float side=i%2==0?1:-1;
   plank.position=new Vector3(RamDoorX+f*(1.4f+i*.35f),.55f+i*1.1f+f*1.5f-f*f*7,-1.55f+side*f*.4f);
   plank.rotation=Quaternion.Euler(0,0,side*f*160);
   plank.GetComponent<Renderer>().sharedMaterial.color=doorOpen?Color.Lerp(new Color(1,.78f,.3f),new Color(.4f,.28f,.18f),f):new Color(.64f,.34f,.15f);
  }
  baitMark.gameObject.SetActive(!doorOpen);doorSignal.GetComponent<Renderer>().sharedMaterial.color=doorOpen?new Color(.35f,1,.65f):new Color(.95f,.6f,.15f);
  var guard=foes[0];
  if(!doorOpen&&(guard.state==1||guard.state==2)){
   float length=7.2f;guard.warning.localScale=new Vector3(length,.065f,.6f);guard.warning.position=new Vector3(guard.x+guard.face*length/2,.045f,-1.6f);
   guard.warning.GetComponent<Renderer>().sharedMaterial.color=guard.state==2?new Color(1,.15f,.08f):guard.t>=.7f?Color.Lerp(new Color(1,.12f,.03f),new Color(1,.65f,.12f),.5f+.5f*Mathf.Sin(guard.t*45)):new Color(.95f,.62f,.1f);
  }
  for(int i=0;i<beacons.Count;i++)beacons[i].GetComponent<Renderer>().sharedMaterial.color=i==checkpoint?new Color(.4f,.95f,.72f):i<=furthestCheckpoint?new Color(.22f,.6f,.48f):new Color(.2f,.42f,.47f);
  PresentCoins();
  hero.transform.localScale=Vector3.one*1.5f;hero.flipX=face<0;hero.color=inv>0&&Mathf.Sin(clock*35)>0?new Color(1,.5f,.5f,.65f):Color.white;
  string state=hp<=0?"Death":(R07KnockbackActive||inv>.35f)&&roll<0?"Hurt":roll>=0?"Roll":atk>=0?"Attack"+combo:!grounded?(vy>0?"Jump":"Fall"):Mathf.Abs(inputMove)>.1f?"Run":"Idle";
  if(hp>0&&r07WallRecovery!=R07WallRecovery.None)SampleR07WallRecovery();
  else if(hp>0&&r07AxeAirborne)SampleR07AxeLaunch();else Play(state);
  keyWorld.gameObject.SetActive(relayStage==0);keyCarried.gameObject.SetActive(relayStage==1);
  keyWorld.position=new Vector3(CoreX,.95f+.06f*Mathf.Sin(clock*3),-2.1f);keyWorld.rotation=Quaternion.Euler(0,0,10*Mathf.Sin(clock*2));
  keyCarried.position=new Vector3(x-face*.4f,y+1.3f,-2.3f);
  finalGate.gameObject.SetActive(relayStage<2);
  relayScreen.GetComponent<Renderer>().sharedMaterial.color=relayStage==2?new Color(.3f,1,.65f):relayStage==1?new Color(.2f,.85f,1):new Color(.85f,.5f,.12f);
  foreach(var v in hiddenVisuals)v.gameObject.SetActive(relayStage==2);foreach(var v in hatchVisuals)v.gameObject.SetActive(relayStage<2);
  if(storyVisual!=null){storyVisual.gameObject.SetActive(!storyItemOwned);storyVisual.GetComponent<Renderer>().sharedMaterial.color=lowerCleared?new Color(1,.8f,.25f):new Color(.4f,.4f,.4f);}
  if(storyCarried!=null){storyCarried.gameObject.SetActive(storyItemOwned);storyCarried.position=new Vector3(x-face*.4f,y+1.3f,-2.3f);}
  if(bossGate!=null)bossGate.gameObject.SetActive(inLower&&bossEngaged&&!lowerCleared);
  Present();
 }
 IEnumerable<Foe> AllFoes(){foreach(var e in foes)yield return e;foreach(var e in lowerFoes)yield return e;}
 // Render interpolation keeps the actor and camera on the same presented sample.
 // Fixed forward composition never flips with facing; the horizon is authored and stationary.
 void SyncPresentation(){previousX=x;previousY=y;accumulator=0;inputMove=0;jumpPressed=rollPressed=attackPressed=interactPressed=false;}
 void Present(){
  if(hero==null||cam==null)return;
  float alpha=Mathf.Clamp01(accumulator/.02f);
  float rx=Mathf.Lerp(previousX,x,alpha),ry=Mathf.Lerp(previousY,y,alpha);
  hero.transform.position=new Vector3(rx,ry-.06f,-1.7f);
  cam.orthographicSize=inLower&&bossEngaged?8.5f:inLower?6.75f:5.625f;cam.transform.position=new Vector3(inLower&&bossEngaged?Mathf.Clamp(rx+1,132.5f,143.5f):Mathf.Clamp(rx+1,inLower?77:7,inLower?128:121),inLower?-13.1f:3.2f,-10);cam.backgroundColor=inLower?new Color(.055f,.055f,.1f):new Color(.07f,.1f,.14f);
  if(inLower&&bossEngaged){
   var boss=lowerFoes.Find(e=>e.exitGuard);
   Vector3 center=cam.transform.position;
   float zoom=cam.orthographicSize;
   FrameR07Phase(boss,ref center.x,ref center.y,ref zoom);
   cam.orthographicSize=zoom;
   cam.transform.position=center+(Vector3)R07CameraOffset(boss);
  }
 }
 void LateUpdate(){if(sevenActive)PresentSeven();}
 void Update(){if(sevenActive)UpdateSeven();}
    static Font CreateWhiteboxFont()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        // Browser players cannot rely on the host's installed Chinese fonts.
        return Resources.Load<Font>("NeonUI/FusionPixel");
#else
        string[] fontNames = Application.platform == RuntimePlatform.OSXEditor || Application.platform == RuntimePlatform.OSXPlayer
            ? new[] { "Arial Unicode MS", "Heiti TC", "Hiragino Sans GB", "Arial" }
            : new[] { "Microsoft JhengHei", "Microsoft YaHei", "Arial Unicode MS", "Arial" };
        return Font.CreateDynamicFontFromOSFont(fontNames, 20);
#endif
    }
 void Text(float xx,float yy,float w,float h,string s,int size=18,Color? color=null){var st=new GUIStyle(GUI.skin.label){font=font,fontSize=size,wordWrap=true};st.normal.textColor=color??Color.white;GUI.Label(new Rect(xx,yy,w,h),s,st);}
 void OnGUI(){
  if(!sevenActive)return;
  GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(Screen.width/1280f,Screen.height/720f,1));
  DrawSeven();
 }
 void DrawCombatRect(Rect r,Color c){
  var a=cam.WorldToViewportPoint(new Vector3(r.xMin,r.yMax,-2));var b=cam.WorldToViewportPoint(new Vector3(r.xMax,r.yMin,-2));
  float xx=a.x*1280,yy=(1-a.y)*720,ww=(b.x-a.x)*1280,hh=(a.y-b.y)*720;if(xx+ww<0||xx>1280||yy+hh<0||yy>720)return;
  GUI.color=c;GUI.DrawTexture(new Rect(xx,yy,ww,2),Texture2D.whiteTexture);GUI.DrawTexture(new Rect(xx,yy+hh,ww,2),Texture2D.whiteTexture);GUI.DrawTexture(new Rect(xx,yy,2,hh),Texture2D.whiteTexture);GUI.DrawTexture(new Rect(xx+ww,yy,2,hh),Texture2D.whiteTexture);GUI.color=Color.white;
 }
 void DrawCombatLine(Vector2 from,Vector2 to,Color color){
  Vector3 a=cam.WorldToViewportPoint(new Vector3(from.x,from.y,-2)),b=cam.WorldToViewportPoint(new Vector3(to.x,to.y,-2));
  Vector2 start=new Vector2(a.x*1280,(1-a.y)*720),end=new Vector2(b.x*1280,(1-b.y)*720),delta=end-start;
  Matrix4x4 matrix=GUI.matrix;Color previous=GUI.color;
  GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,start);
  GUI.color=color;GUI.DrawTexture(new Rect(start.x,start.y,delta.magnitude,2),Texture2D.whiteTexture);
  GUI.matrix=matrix;GUI.color=previous;
 }
 void Assert(bool yes,string name){if(yes)passedChecks++;else failedChecks++;Debug.Log((yes?"TEST_PASS ":"TEST_FAIL ")+name);if(!yes){System.IO.File.WriteAllText(RootPath+"level-test-failed.txt",name);Application.Quit(2);throw new System.Exception(name);}}

 IEnumerator VerifyCamera(){
  yield return null;ResetAll();x=8;checkpoint=0;SyncPresentation();
  var csv=new System.Text.StringBuilder("frame,scenario,heroX,heroY,cameraX,cameraY,screenX,screenY\n");
  bool pendingJump=false,pendingDodge=false; for(int f=0;f<240;f++){
   string scenario=f<30?"right":f<60?"left":f<90?"stop":f<150?"jump":f<190?"roll":f<210?"respawn":"boundary";
   float move=f<30?1:f<60?-1:0;bool jump=f==90,dodge=f==150;
   if(f==190){x=35;y=-6;Respawn();}
   if(f==210){x=-1.4f;y=0;vy=0;SyncPresentation();}
   if(f>=210)move=-1;
   pendingJump|=jump;pendingDodge|=dodge;inputMove=move;accumulator+=1f/60;
   while(accumulator>=.02f){Tick(.02f,move,pendingJump,true,pendingDodge,false);pendingJump=pendingDodge=false;accumulator-=.02f;}
   Visual(1f/60);
   var sp=cam.WorldToViewportPoint(hero.transform.position);
   csv.AppendLine(f+","+scenario+","+hero.transform.position.x+","+hero.transform.position.y+","+cam.transform.position.x+","+cam.transform.position.y+","+sp.x+","+sp.y);
   yield return null;
  }
  System.IO.File.WriteAllText(RootPath+"camera-after.csv",csv.ToString());Debug.Log("CAMERA_PROBE_COMPLETE");Application.Quit();
 }
 void LowerVerificationInput(bool highRoute,ref int step,out float move,out bool jump,out bool attack,out bool interact){
  move=1;jump=attack=interact=false;
  if(highRoute&&step<8){
   if(step==0){move=x<76.6f?1:0;jump=grounded&&x>74.4f&&y<-17.8f;if(grounded&&y>-16.7f)step=1;}
   else if(step==1){if(grounded&&x>77.4f){jump=true;step=2;}}
   else if(step==2){move=x<80.6f?1:0;if(grounded&&y>-15.3f)step=3;}
   else if(step==3){if(grounded&&x>82){jump=true;step=4;}}
   else if(step==4){move=x<85.5f?1:0;if(grounded&&y>-14.1f)step=5;}
   else if(step==5){if(grounded&&x>86.5f){jump=true;step=6;}}
   else if(step==6){move=x<90.5f?1:0;if(grounded&&y>-14.1f)step=7;}
   else if(step==7&&x>105.5f&&y<-17)step=8;
   return;
  }
  if(lift!=null&&x>=110.8f&&x<114.9f&&!liftCrossed){
   move=Mathf.Abs(x-111.5f)>.12f?Mathf.Sign(111.5f-x):0;attack=true;
   if(y>=-13.65f){move=1;jump=grounded;}return;
  }
  var boss=lowerFoes.Find(e=>e.exitGuard&&e.hp>0);
  if(boss!=null&&bossEngaged){
   float dist=boss.x-x;move=Mathf.Abs(dist)>1.4f?Mathf.Sign(dist):0;face=dist>=0?1:-1;attack=true;
   jump=grounded&&((boss.state==1&&!BossIsBeam(boss)&&boss.t>BossWindup(boss)-.23f)||(boss.y>y+1&&Mathf.Abs(dist)<4));return;
  }
  Foe near=null;foreach(var e in lowerFoes)if(e.hp>0&&Mathf.Abs(e.x-x)<2.05f&&Mathf.Abs(y-e.y)<.3f){near=e;break;}
  if(near!=null){move=Mathf.Abs(near.x-x)>1.55f?(near.x>x?1:-1):0;face=near.x>x?1:-1;attack=true;}
  jump=grounded&&((x>80.1f&&x<81.1f)||(x>97.1f&&x<98.1f)||(x>114.1f&&x<115.1f));
  interact=Mathf.Abs(x-lowerReturnX)<.8f&&grounded&&storyItemOwned;
 }
 IEnumerator VerifyLevel(){
  yield return null;ResetAll();int frame=0;float maxY=0;Sprite runA=null;bool runChanged=false,jumpSeen=false,attackSeen=false;
  // Continuous control-driven playthrough: no position warps, no removed enemies.
  int relayBotPhase=0,lowerBotStep=0;bool lockedGateSeen=false,returnCheckpointSeen=false;
  while(!won&&frame<10000){
   float move=1;bool attack=false,dodge=false,jump=false,interact=false;
   Foe near=null;foreach(var e in foes)if(e.hp>0&&Mathf.Abs(e.x-x)<2.05f&&Mathf.Abs(y)<.3f){near=e;break;}
   if(doorOpen&&near!=null){move=Mathf.Abs(near.x-x)>1.55f?(near.x>x?1:-1):0;face=near.x>x?1:-1;attack=true;}
   if(!doorOpen&&x>14){
    var guard=foes[0];attack=false;
    move=x<22.85f?1:0;
    if(guard.state==1&&guard.face>0&&guard.t>.76f&&roll<0){move=-1;dodge=true;}
   }
   if(grounded&&((x>10.8f&&x<12.1f)||(x>24.2f&&x<25.2f)||(x>42.2f&&x<43.1f)||(x>77.2f&&x<78.1f)||(x>93.2f&&x<94.1f)||(x>109.2f&&x<110.1f)))jump=true;
   if(relayBotPhase==0&&relayStage==1&&x>=126.4f){
    lockedGateSeen=!won&&relayStage==1;relayBotPhase=1;
   }
   if(relayBotPhase==1){
    move=-1;attack=false;dodge=false;
    jump=grounded&&((x<114.8f&&x>114.1f)||(x<98.8f&&x>98.1f)||(x<81.8f&&x>81.1f));
    if(checkpoint<6)returnCheckpointSeen=true;
    if(Mathf.Abs(x-RelayX)<.4f&&grounded){move=0;jump=false;interact=true;relayBotPhase=2;}
   }else if(relayBotPhase==2){
    attack=dodge=jump=false;move=1;
    if(!inLower){
     move=x<72.4f?1:0;
     if(hiddenRouteVisited){relayBotPhase=3;move=1;}
    }else{
     LowerVerificationInput(false,ref lowerBotStep,out move,out jump,out attack,out interact);
    }
   }
   if(!inLower&&spikes!=null&&grounded&&((move>0&&x>48.5f&&x<49)||(move<0&&x<54.2f&&x>53.7f)))jump=true;
   inputMove=move;Tick(.02f,move,jump,true,dodge,attack,interact);Visual(.02f);maxY=Mathf.Max(maxY,y);frame++;
   if(animState=="Run"){if(runA==null)runA=hero.sprite;else if(runA!=hero.sprite)runChanged=true;}
   if(animState=="Jump")jumpSeen=true;if(animState.StartsWith("Attack"))attackSeen=true;
   if(frame%3==0)yield return null;
  }

  Debug.Log("ROUTE_END x="+x+" y="+y+" hp="+hp+" liftPassed="+liftCrossed+" frame="+frame);
  Assert(won&&kills==6&&checkpoint==6,"normal entry story pickup end return and final completion");
  Assert(runChanged&&jumpSeen&&attackSeen&&returnCheckpointSeen&&lockedGateSeen,"movement animation and relay backtracking remain valid");
  Assert(doorOpen&&ramImpacts==1&&relayStage==2&&relayDeliveries==1,"ram door and relay remain coherent");
  Assert(storyItemOwned&&storyPickups==1&&hiddenRouteVisited,"story archive collected once and carried to surface");
  Assert(lowerModules.Count==20,"return loop removed and eight boss platforms present");
  ResetAll();relayStage=2;corePickups=relayDeliveries=1;EnterLower();int highStep=0,highFrames=0;bool bypass=false;
  while(inLower&&highFrames<4200){float mv;bool j,a,e;LowerVerificationInput(true,ref highStep,out mv,out j,out a,out e);inputMove=mv;Tick(.02f,mv,j,true,false,a,e);Visual(.02f);highFrames++;if(x>102&&lowerFoes[0].hp==lowerFoes[0].maxHP)bypass=true;if(highFrames%3==0)yield return null;}
  Assert(!inLower&&storyItemOwned&&bypass,"high route bypasses first guard and returns directly from end");
  Assert(LowerCoinsCollected()==3,"high branch keeps three collectible rewards without a return loop");
  EnterLower();hp=0;Respawn();Visual(.02f);
  Assert(inLower&&storyItemOwned&&storyPickups==1&&lowerCleared,"death keeps story inventory and defeated end guard");
  x=lowerStoryX;CollectStoryItem();CollectStoryItem();Assert(storyPickups==1,"story archive cannot be duplicated");
  x=lowerReturnX;y=-18;UseLowerInteraction();Assert(!inLower&&storyItemOwned,"end interaction returns without consuming story item");
  ResetAll();relayStage=2;corePickups=relayDeliveries=1;EnterLower();x=lowerReturnX;y=-18;UseLowerInteraction();Assert(inLower&&!storyItemOwned,"exit refuses before archive is acquired");
  x=lowerCheckpointX;y=-18;Tick(.02f,0,false,true,false,false);hp=0;Respawn();Assert(inLower&&x==lowerCheckpointX&&!storyItemOwned,"death before archive restores valid lower checkpoint");
  ResetAll();Visual(.02f);Assert(!inLower&&!storyItemOwned&&storyPickups==0&&relayStage==0&&coinsTaken==0,"restart restores item world and all progression");
  // Isolated boundary checks use the exact same runtime rectangles and damage methods.
  var enemy=foes[0];foreach(var f in foes)f.hp=0;enemy.hp=enemy.maxHP=tuning.enemyHP;enemy.y=0;enemy.state=0;x=20;y=0;face=1;combo=1;atk=tuning.attackWindup;
  enemy.x=22.19f;swingHits.Clear();AttackHit();Assert(enemy.hp==40,"front inside 2.20m center limit hits for 20");
  enemy.hp=60;enemy.x=22.21f;swingHits.Clear();AttackHit();Assert(enemy.hp==60,"beyond front rectangle boundary misses");
  enemy.x=19.9f;swingHits.Clear();AttackHit();Assert(enemy.hp==40,"a strike connects when the player overlaps the foe");
  enemy.hp=60;enemy.x=19.3f;swingHits.Clear();AttackHit();Assert(enemy.hp==60,"a foe behind and clear of the player is outside the strike");
  enemy.x=21;enemy.y=1.71f;swingHits.Clear();AttackHit();Assert(enemy.hp==60,"nonoverlapping vertical ranges miss");
  enemy.y=1.69f;swingHits.Clear();AttackHit();Assert(enemy.hp==40,"overlapping vertical edge hits");
  enemy.y=0;enemy.hp=60;atk=.11f;swingHits.Clear();AttackHit();Assert(enemy.hp==60,"attack windup deals no damage");
  atk=.25f;AttackHit();Assert(enemy.hp==60,"attack recovery deals no damage");
  atk=.12f;for(int i=0;i<10;i++)AttackHit();Assert(enemy.hp==40,"one target takes damage only once per swing");
  enemy.hp=60;combo=3;swingHits.Clear();AttackHit();Assert(enemy.hp==30,"third strike deals 30");
  enemy.hp=60;combo=1;enemy.state=3;swingHits.Clear();AttackHit();Assert(enemy.hp==30,"counter strike applies 1.5 multiplier");
  enemy.state=2;enemy.face=-1;enemy.x=22.34f;hp=100;inv=0;roll=-1;Damage(enemy);Assert(hp==80,"enemy rectangle inside 2.35m center reach hits for 20");
  enemy.x=22.36f;hp=100;inv=0;Damage(enemy);Assert(hp==100,"outside enemy reach misses");
  enemy.x=21.5f;enemy.face=1;Damage(enemy);Assert(hp==100,"enemy cannot hit behind its facing");
  enemy.face=-1;roll=.1f;inv=0;Damage(enemy);Assert(hp==100,"dodge invulnerability window prevents damage");
  roll=.43f;Damage(enemy);Assert(hp==80,"after dodge invulnerability player is vulnerable");
  Damage(enemy);Assert(hp==80,"post hit invulnerability prevents immediate repeat damage");
  inv=0;roll=-1;Damage(enemy,true);Assert(hp==50,"door guard ram hit deals 30");
  var finalGuard = lowerFoes.Find(e => e.exitGuard);
  bossEngaged = true;
  PlaceR07Test(finalGuard, R07Move.Ram, R07RamStart - SevenStep, 1.92f);
  float releaseX = x;
  for (int i = 0; i < 8 && finalGuard.t < R07RamEnd; i++) TickBoss(finalGuard, SevenStep);
  Assert(Mathf.Abs(finalGuard.x - releaseX) < .001f, "R-07 stops at the launch-frame target");
  Assert(hp == tuning.playerHP - tuning.r07RamDamage, "R-07 shoulder deals the configured damage");
  Assert(tuning.playerHP==100&&tuning.enemyHP==60&&tuning.bossHP==240,"authoritative health tuning loaded");
  ResetAll();relayStage=2;corePickups=relayDeliveries=1;x=72.4f;y=0;grounded=true;int beforeFalls=falls;
  for(int i=0;i<65&&!inLower;i++){Tick(.02f,0,false,true,false,false);Visual(.02f);if(i%3==0)yield return null;}
  Assert(inLower&&hp==100&&falls==beforeFalls,"safe drop remains nonlethal");
  ResetAll();Assert(!storyItemOwned&&lowerFoes[0].hp==60&&lowerFoes[2].hp==240,"restart restores normal and guard health values");
  Debug.Log("LEVEL_VERIFY_OK assertions="+passedChecks+" frames="+frame);
  System.IO.File.WriteAllText(RootPath+"level-verified.json",$@"{{""passed"":{passedChecks},""failed"":{failedChecks},""normalEntryStoryReturn"":true,""simulationFrames"":{frame}}}");
  yield return new WaitForSeconds(.15f);Application.Quit();
 }
}
