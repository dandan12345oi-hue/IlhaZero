using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed partial class IlhaZeroGame : MonoBehaviour {
    public const float WorldRadius = 75f;
    public static IlhaZeroGame Instance {get; private set;}
    public readonly List<IZActor> actors = new List<IZActor>();
    public IZActor player;
    Camera cam;
    float yaw, pitch=12, elapsed, zoneRadius=70, nextTick;
    bool ended, victory;
    int moveFinger=-1, lookFinger=-1;
    Vector2 moveOrigin, moveDelta, lastMouse;
    bool firing, aiming, sprint, jump, crouch, reload, heal, grenade, swap;
    readonly List<IZLoot> loot=new List<IZLoot>();
    LineRenderer ring;
    Material tracerMaterial;
    readonly System.Random rng=new System.Random(1907);
    readonly List<IZBlast> blasts=new List<IZBlast>();
    float day;
    Light sun;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void RegisterBoot() { SceneManager.sceneLoaded -= OnSceneLoaded; SceneManager.sceneLoaded += OnSceneLoaded; }
    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) { Boot(); }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() {
        if(FindFirstObjectByType<IlhaZeroGame>()) return;
        new GameObject("Ilha Zero runtime").AddComponent<IlhaZeroGame>();
    }
    string startupFailure;
    string startupStage = "boot";
    void Awake() {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance=this;
        try { InitializeGame(); }
        catch (Exception ex) {
            startupFailure = startupStage + "\n" + ex.ToString();
            Debug.LogException(ex);
        }
    }
    void InitializeGame() {
        // A fallback/default scene may already contain a camera and audio listener.
        foreach (var existing in FindObjectsByType<Camera>(FindObjectsSortMode.None)) existing.enabled = false;
        foreach (var existing in FindObjectsByType<AudioListener>(FindObjectsSortMode.None)) existing.enabled = false;
        Debug.Log("Ilha Zero runtime: initializing scene " + SceneManager.GetActiveScene().name);
         Application.targetFrameRate=60; QualitySettings.vSyncCount=0;
        if(Application.isMobilePlatform) Screen.orientation=ScreenOrientation.LandscapeLeft;
        RenderSettings.ambientLight=new Color(.48f,.52f,.49f);
        RenderSettings.fog=true; RenderSettings.fogColor=new Color(.63f,.70f,.72f);
        RenderSettings.fogMode=FogMode.Linear; RenderSettings.fogStartDistance=65; RenderSettings.fogEndDistance=170;
        var g=new GameObject("Sun"); sun=g.AddComponent<Light>(); sun.type=LightType.Directional; sun.intensity=1.15f; g.transform.rotation=Quaternion.Euler(42,-35,0);
        var c=new GameObject("TPS Camera"); c.tag="MainCamera"; cam=c.AddComponent<Camera>(); c.AddComponent<AudioListener>(); cam.fieldOfView=65; cam.farClipPlane=220;
        startupStage = "mapa / construcoes";
        BuildWorld();
        startupStage = "zona segura / materiais";
        ring=new GameObject("Safe zone").AddComponent<LineRenderer>(); ring.useWorldSpace=true;ring.loop=true;ring.positionCount=96;ring.startWidth=ring.endWidth=.18f;
        ring.material=Mat(new Color(.25f,.8f,1),true); tracerMaterial=Mat(new Color(1,.8f,.25f),true);
        UpdateZone();
        startupStage = "audio / clima / lobby";
        InitExpansion();
        if (island == null || island.blocks == null || island.vehicles == null) throw new InvalidOperationException("IslandMap is missing or invalid.");
        Debug.Log("Ilha Zero runtime: lobby ready");
    }
    float Range(float a,float b)=>(float)(a+rng.NextDouble()*(b-a));
    Material Mat(Color color,bool unlit=false) {
        var template=Resources.Load<Material>(unlit?"UnlitTemplate":"LitTemplate"); Shader s=Shader.Find(unlit?"Unlit/Color":"Standard"); if(!s) s=Shader.Find("Sprites/Default");
        var m=template?new Material(template):new Material(s);m.color=color;return m;
    }
    GameObject Block(string name,Vector3 p,Vector3 scale,Color color,PrimitiveType kind=PrimitiveType.Cube) {
        var g=GameObject.CreatePrimitive(kind);g.name=name;g.transform.position=p;g.transform.localScale=scale;
        var renderer=g.GetComponent<MeshRenderer>(); if(!renderer) throw new InvalidOperationException("MeshRenderer ausente: "+name);
        if(!g.GetComponent<Collider>()) { if(kind==PrimitiveType.Sphere) g.AddComponent<SphereCollider>(); else if(kind==PrimitiveType.Capsule||kind==PrimitiveType.Cylinder) g.AddComponent<CapsuleCollider>(); else g.AddComponent<BoxCollider>(); }
        renderer.sharedMaterial=Mat(color);return g;
    }
    void BuildWorld() { BuildIsland(); }
    IZActor SpawnActor(Vector3 pos,bool human,int preferredSkin=-1) {
        var g=new GameObject(human?"Player":"Bot "+actors.Count);g.transform.position=pos+Vector3.up*.15f;
        var a=g.AddComponent<IZActor>();a.Init(human,Mat(human?new Color(.23f,.48f,.35f):new Color(.58f,.27f,.19f)),preferredSkin);actors.Add(a);return a;
    }
    void SpawnLoot(Vector3 pos,int kind) {
        if(Physics.CheckSphere(pos,.40f))return;
        var obj=Block("Loot",pos,new Vector3(.5f,.4f,.5f),kind==0?new Color(.92f,.72f,.17f):kind==1?new Color(.2f,.9f,.55f):kind==2?new Color(.4f,.7f,.95f):kind==3?new Color(.65f,.65f,.75f):new Color(.8f,.4f,.9f));
        obj.GetComponent<Collider>().enabled=false;Destroy(obj.GetComponent<Collider>());loot.Add(new IZLoot{obj=obj,kind=kind});
    }
    Rect R(float x,float y,float w,float h)=>new Rect(x*Screen.width,y*Screen.height,w*Screen.width,h*Screen.height);
    Rect fireRect=>R(.85f,.57f,.13f,.20f);
    Rect aimRect=>R(.86f,.33f,.12f,.17f);
    Rect jumpRect=>R(.71f,.76f,.12f,.18f);
    Rect crouchRect=>R(.58f,.76f,.12f,.18f);
    Rect reloadRect=>R(.85f,.80f,.13f,.15f);
    Rect healRect=>R(.44f,.83f,.12f,.12f);
    Rect grenadeRect=>R(.71f,.57f,.12f,.16f);
    Rect swapRect=>R(.58f,.58f,.12f,.16f);
    void ReadInput() {
        firing=aiming=sprint=jump=crouch=reload=heal=grenade=swap=false;
        if(!Application.isMobilePlatform) {
            moveDelta=new Vector2((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
            Vector2 mouse=Input.mousePosition; if((Input.GetMouseButton(1)||Input.GetMouseButton(2))&&!Input.GetMouseButtonDown(1)&&!Input.GetMouseButtonDown(2)){yaw+=(mouse.x-lastMouse.x)*.18f*sensitivity;pitch-=(mouse.y-lastMouse.y)*.18f*sensitivity;}lastMouse=mouse;
            aiming=Input.GetMouseButton(1);firing=Input.GetMouseButton(0);sprint=Input.GetKey(KeyCode.LeftShift);
            jump=Input.GetKeyDown(KeyCode.Space);crouch=Input.GetKeyDown(KeyCode.C);reload=Input.GetKeyDown(KeyCode.R);heal=Input.GetKeyDown(KeyCode.H);grenade=Input.GetKeyDown(KeyCode.G);swap=Input.GetKeyDown(KeyCode.Q);
            return;
        }
        bool moveAlive=false,lookAlive=false;
        foreach(Touch t in Input.touches){
            Vector2 q=new Vector2(t.position.x,Screen.height-t.position.y);
            bool start=t.phase==TouchPhase.Began,finish=t.phase==TouchPhase.Canceled||t.phase==TouchPhase.Ended;
            if(finish)continue;
            if(t.fingerId==moveFinger){moveAlive=true; moveDelta=Vector2.ClampMagnitude((t.position-moveOrigin)/(Screen.height*.14f),1);continue;}
            if(t.fingerId==lookFinger){lookAlive=true;if(!start){yaw+=t.deltaPosition.x*.16f*sensitivity;pitch-=t.deltaPosition.y*.16f*sensitivity;}continue;}
            if(fireRect.Contains(q)){firing=true;continue;}
            if(aimRect.Contains(q)){aiming=true;continue;}
            if(jumpRect.Contains(q)){jump|=start;continue;}
            if(crouchRect.Contains(q)){crouch|=start;continue;}
            if(reloadRect.Contains(q)){reload|=start;continue;}
            if(healRect.Contains(q)){heal|=start;continue;}
            if(grenadeRect.Contains(q)){grenade|=start;continue;}
            if(swapRect.Contains(q)){swap|=start;continue;}
            if(start&&q.x<Screen.width*.42f&&q.y>Screen.height*.40f&&moveFinger<0){moveFinger=t.fingerId;moveOrigin=t.position;moveAlive=true;moveDelta=Vector2.zero;}
            else if(start&&q.x>Screen.width*.42f&&lookFinger<0){lookFinger=t.fingerId;lookAlive=true;}
        }
        if(!moveAlive){moveFinger=-1;moveDelta=Vector2.zero;}if(!lookAlive)lookFinger=-1;
        sprint=moveDelta.magnitude>.92f&&!aiming;
    }
    void Update() {
        if(startupFailure != null || mode==0)return;
        if(mode==2){UpdateOnline();return;}
        if(!player)return;
        if(ended){if(Input.GetKeyDown(KeyCode.Return))Restart();return;}
        ReadInput();pitch=Mathf.Clamp(pitch,-22,63);
        if(UpdateExpansion())return;
        elapsed+=Time.deltaTime;day+=Time.deltaTime;
        UpdateWeather();
        zoneRadius=mode==3?70:Mathf.Max(7,70-Mathf.Max(0,elapsed-25)*.25f);
        UpdateZone();
        Vector3 move=Quaternion.Euler(0,yaw,0)*new Vector3(moveDelta.x,0,moveDelta.y);
        if(crouch)player.ToggleCrouch();
        player.Move(move,sprint,aiming,jump,yaw);
        if(reload)player.Reload();if(heal)player.Heal();if(swap)player.Swap();
        if(firing)player.Fire(cam.transform.position,cam.transform.forward);
        if(grenade&&player.grenades>0){player.grenades--;ThrowGrenade();}
        if(mode!=3){foreach(var a in actors)if(a!=player&&a.Alive)AI(a);}
        else if(elapsed>nextTrainingReset){nextTrainingReset=elapsed+3;ResetTrainingTargets();}
        if(mode!=3&&elapsed>=nextTick){nextTick=elapsed+1;foreach(var a in actors)if(a.Alive&&Flat(a.transform.position).magnitude>zoneRadius)a.Damage(3+Mathf.FloorToInt(elapsed/90),null);}
        for(int i=loot.Count-1;i>=0;i--){var l=loot[i];if(Vector3.Distance(l.obj.transform.position,player.transform.position)<1.5f&&player.Alive){
            if(!player.Pickup(l.kind))continue;Destroy(l.obj);loot.RemoveAt(i);
        }}
        for(int i=blasts.Count-1;i>=0;i--){var b=blasts[i];if(Time.time<b.at)continue;var center=b.obj.transform.position;PlayEffect(1,center);foreach(var a in actors)if(a.Alive&&Vector3.Distance(a.transform.position,center)<5)a.Damage(45,player);Destroy(b.obj);blasts.RemoveAt(i);}
        if(!player.Alive||(mode!=3&&AliveCount()==1)){ended=true;victory=player.Alive;}
    }
    void ThrowGrenade(){
        var g=GameObject.CreatePrimitive(PrimitiveType.Sphere);g.transform.position=player.transform.position+Vector3.up*1.4f+cam.transform.forward*.8f;g.transform.localScale=Vector3.one*.22f;
        g.GetComponent<Renderer>().sharedMaterial=Mat(new Color(.25f,.3f,.14f));var rb=g.AddComponent<Rigidbody>();rb.AddForce((cam.transform.forward+Vector3.up*.42f)*11,ForceMode.VelocityChange);
        blasts.Add(new IZBlast{obj=g,at=Time.time+2.4f});
    }
    static Vector3 Flat(Vector3 v)=>new Vector3(v.x,0,v.z);
    void AI(IZActor a) {
        IZActor target=null;float best=10000;
        foreach(var b in actors){if(b==a||!b.Alive)continue;float d=(b.transform.position-a.transform.position).sqrMagnitude;if(d<best){best=d;target=b;}}
        if(!target)return;
        Vector3 delta=Flat(target.transform.position-a.transform.position);
        Vector3 direction=delta.normalized;bool outside=Flat(a.transform.position).magnitude>zoneRadius-2;
        if(outside)direction=-Flat(a.transform.position).normalized;
        Vector3 origin=a.transform.position+Vector3.up*1.25f;
        bool blocked=Physics.Raycast(origin,direction,2f);
        if(blocked)direction=Quaternion.Euler(0,a.StrafeSign*75,0)*direction;
        if(!outside&&delta.magnitude<9&&!blocked)direction=Quaternion.Euler(0,a.StrafeSign*90,0)*direction*.42f;
        a.Move(direction,!outside&&best>225,false,false,Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg);
        if(best<34*34){Vector3 aim=target.transform.position+Vector3.up*1.0f-origin;
            if(Physics.Raycast(origin,aim.normalized,out var hit,35)&&hit.collider.GetComponentInParent<IZActor>()==target){
                if(a.mag==0)a.Reload();else a.Fire(origin,(aim.normalized+UnityEngine.Random.insideUnitSphere*.08f).normalized);
            }}
    }
    int AliveCount(){int n=0;foreach(var a in actors)if(a.Alive)n++;return n;}
    void UpdateZone(){for(int i=0;i<ring.positionCount;i++){float t=i*Mathf.PI*2/ring.positionCount;ring.SetPosition(i,new Vector3(Mathf.Cos(t)*zoneRadius,.15f,Mathf.Sin(t)*zoneRadius));}}
    void LateUpdate(){
        if(!player)return;
        var rot=Quaternion.Euler(pitch,yaw,0);
        var focus=player.transform.position+Vector3.up*(player.IsCrouched?1.05f:1.45f);
        var desired=focus+rot*new Vector3(.75f,.1f,aiming?-2.2f:-4.4f);
        Vector3 path=desired-focus;
        if(Physics.SphereCast(focus,.16f,path.normalized,out var hit,path.magnitude,~(1<<2),QueryTriggerInteraction.Ignore))desired=focus+path.normalized*Mathf.Max(.15f,hit.distance-.2f);
        cam.transform.SetPositionAndRotation(desired,rot);cam.fieldOfView=Mathf.Lerp(cam.fieldOfView,aiming?47:65,Time.deltaTime*12);
    }
    public void Tracer(Vector3 from,Vector3 to){
        var g=new GameObject("Tracer");var l=g.AddComponent<LineRenderer>();l.material=tracerMaterial;l.positionCount=2;l.startWidth=.025f;l.endWidth=.008f;l.SetPosition(0,from);l.SetPosition(1,to);Destroy(g,.06f);
    }
    void Restart(){CloseNetwork();SceneManager.LoadScene(SceneManager.GetActiveScene().name);}
    void OnGUI(){
        if (startupFailure != null) {
            GUI.Box(R(.08f,.12f,.84f,.76f), "Ilha Zero - erro de inicializacao");
            GUI.TextArea(R(.12f,.20f,.76f,.40f), startupFailure);
            if (GUI.Button(R(.34f,.64f,.32f,.12f), "Tentar novamente")) Restart();
            return;
        }
        if(mode==0||mode==2&&player==null){DrawLobby();return;}
        if(!player)return;
        GUI.skin.label.fontSize=Mathf.Max(14,Screen.height/31);GUI.skin.box.fontSize=GUI.skin.label.fontSize;
        GUI.Box(R(.015f,.018f,.37f,.13f),"HP "+Mathf.CeilToInt(player.hp)+"  |  "+player.WeaponName+" "+player.mag+"/"+player.reserve+"\nVivos "+AliveCount()+"  |  Kills "+player.kills+"  |  Zona "+Mathf.CeilToInt(zoneRadius)+" m");
        GUI.Box(R(.41f,.018f,.21f,.07f),mode==2?"ILHA ZERO • ONLINE":mode==3?"TREINAMENTO":"ILHA ZERO • OFFLINE");
        GUI.Label(R(.493f,.475f,.04f,.08f),"+");
        if(Application.isMobilePlatform){
            GUI.Box(R(.035f,.60f,.28f,.32f),"MOVIMENTO");if(moveFinger>=0)GUI.Box(new Rect(moveOrigin.x-18+moveDelta.x*45,Screen.height-moveOrigin.y-18-moveDelta.y*45,36,36),"●");
            GUI.Box(fireRect,"ATIRAR");GUI.Box(aimRect,"MIRA");GUI.Box(jumpRect,"PULAR");GUI.Box(crouchRect,"POSTURA");GUI.Box(reloadRect,"RECARREGAR");GUI.Box(healRect,"CURA "+player.medkits);GUI.Box(grenadeRect,"GRANADA "+player.grenades);GUI.Box(swapRect,"ARMA");
        }else GUI.Label(R(.015f,.86f,.85f,.10f),"WASD • mouse direito mira/olhar • esquerdo tiro • Shift correr • C postura • Espaço pulo • R recarga • H cura • G granada • Q arma");
        DrawExpansion();
        if(ended){GUI.Box(R(.25f,.25f,.50f,.34f),victory?"VITÓRIA":"ELIMINADO");if(GUI.Button(R(.36f,.43f,.28f,.10f),"JOGAR NOVAMENTE"))Restart();}
    }
    sealed class IZLoot{public GameObject obj;public int kind;}
    sealed class IZBlast{public GameObject obj;public float at;}
}
public sealed partial class IZActor : MonoBehaviour {
    public bool Alive=>hp>0;
    public bool IsCrouched{get;private set;}
    public float hp=100;
    public int mag=30,reserve=90,medkits=2,grenades=2,kills;
    public int StrafeSign{get;private set;}
    public string WeaponName=>WeaponNames[weapon];
    int weapon; float nextFire,reloadUntil,vertical; readonly int[] storedMags={30,20,8,5};
    CharacterController cc; Animator anim; GameObject model, fallback;
    string lastAnim="";
    bool human;
    int Capacity=>Capacities[weapon];
    public void Init(bool isHuman,Material mat,int preferredSkin=-1){
        human=isHuman;StrafeSign=UnityEngine.Random.value<.5f?-1:1;
        gameObject.layer=human?2:0;
        cc=gameObject.AddComponent<CharacterController>();cc.height=1.8f;cc.radius=.30f;cc.center=Vector3.up*.9f;cc.stepOffset=.25f;
        var prefab=Resources.Load<GameObject>("Models/operador");
        if(prefab){
            model=Instantiate(prefab,transform);model.transform.localPosition=Vector3.zero;
            var renders=model.GetComponentsInChildren<Renderer>();if(renders.Length>0){
                Bounds b=renders[0].bounds;foreach(var r in renders)b.Encapsulate(r.bounds);
                if(b.size.y>.01f){float s=1.8f/b.size.y;model.transform.localScale*=s;

                    // Recompute bounds after scaling for exact ground alignment.
                    b=renders[0].bounds;foreach(var r in renders)b.Encapsulate(r.bounds);model.transform.position+=Vector3.up*(transform.position.y-b.min.y);
                }
            }
            foreach(var c in model.GetComponentsInChildren<Collider>()){c.enabled=false;Destroy(c);}
            anim=model.GetComponent<Animator>();if(!anim)anim=model.AddComponent<Animator>();
            var controller=Resources.Load<RuntimeAnimatorController>("OperatorController");if(controller)anim.runtimeAnimatorController=controller;
            anim.applyRootMotion=false;
        } else {
            fallback=GameObject.CreatePrimitive(PrimitiveType.Capsule);fallback.transform.SetParent(transform,false);fallback.transform.localPosition=Vector3.up*.9f;fallback.transform.localScale=new Vector3(.6f,.9f,.6f);fallback.GetComponent<Renderer>().sharedMaterial=mat;fallback.GetComponent<Collider>().enabled=false;Destroy(fallback.GetComponent<Collider>());
        }
        if(!human){reserve=180;medkits=0;}
        ApplySkin(preferredSkin>=0?preferredSkin:isHuman?IlhaZeroGame.Instance.SelectedSkin:UnityEngine.Random.Range(0,4));
        EquipVisual();Play("idle");
    }
    void Play(string s){if(!anim||!anim.runtimeAnimatorController||lastAnim==s||!anim.HasState(0,Animator.StringToHash("Base Layer."+s)))return;anim.CrossFadeInFixedTime(Animator.StringToHash("Base Layer."+s),.12f);lastAnim=s;}
    public void ToggleCrouch(){
        if(!Alive)return;
        if(IsCrouched&&Physics.CheckSphere(transform.position+Vector3.up*1.50f,.22f,~(1<<gameObject.layer),QueryTriggerInteraction.Ignore))return;
        IsCrouched=!IsCrouched;cc.height=IsCrouched?1.15f:1.8f;cc.center=Vector3.up*cc.height*.5f;
        if(fallback){fallback.transform.localPosition=cc.center;fallback.transform.localScale=new Vector3(.6f,cc.height*.5f,.6f);}
    }
    public void Move(Vector3 move,bool run,bool aim,bool jump,float facing){
        if(!Alive)return;
        if(Airborne){MoveAir(move,facing);return;}
        if(reloadUntil>0&&Time.time>=reloadUntil){int amount=Mathf.Min(Capacity-mag,reserve);reserve-=amount;mag+=amount;reloadUntil=0;}
        float speed=Driving?13: IsCrouched?2:aim?2.5f:run?6:4;
        transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.Euler(0,facing,0),Time.deltaTime*18);
        if(cc.isGrounded){vertical=-2;if(jump&&!IsCrouched)vertical=5.5f;}else vertical-=18*Time.deltaTime;
        cc.Move((Vector3.ClampMagnitude(move,1)*speed+Vector3.up*vertical)*Time.deltaTime);
        string clip=reloadUntil>0?"reload":!cc.isGrounded?"jump_loop":IsCrouched?(move.magnitude>.1f?"crouch_walk":"crouch_idle"):move.magnitude>.1f?(run?"sprint":"walk"):(aim?"aim_idle":"idle");Play(clip);
    }
    public void Reload(){if(Alive&&reloadUntil==0&&mag<Capacity&&reserve>0){reloadUntil=Time.time+1.6f;Play("reload");}}
    public void Swap(){if(!Alive)return;reloadUntil=0;SelectWeapon((weapon+1)%WeaponNames.Length);}
    public void Heal(){if(Alive&&medkits>0&&hp<100){medkits--;hp=Mathf.Min(100,hp+40);IlhaZeroGame.Instance.PlayEffect(2,transform.position);}}
    public void Fire(Vector3 origin,Vector3 dir){
        if(!Alive||Airborne||Driving||reloadUntil>0||Time.time<nextFire)return;
        if(mag<=0){Reload();return;}mag--;nextFire=Time.time+(human?FireIntervals[weapon]:.55f);
        if(human)IlhaZeroGame.Instance.ApplyRecoil(weapon);
        Vector3 eye=transform.position+Vector3.up*(IsCrouched?.85f:1.25f);Vector3 point=origin+dir*80;
        // Select aim point from camera, then check obstruction from character.
        int mask=human?~(1<<2):~0;
        if(Physics.Raycast(origin,dir,out var aimHit,80,mask,QueryTriggerInteraction.Ignore))point=aimHit.point;
        Vector3 muzzle=eye+transform.forward*.38f;Vector3 ray=point-muzzle;
        if(ray.sqrMagnitude<.01f)return;
        if(Physics.Raycast(muzzle,ray.normalized,out var h,ray.magnitude+.1f,mask,QueryTriggerInteraction.Ignore)){
            var other=h.collider.GetComponentInParent<IZActor>();if(other&&other!=this)other.Damage(human?WeaponDamage[weapon]:9,this);point=h.point;
        }
        IlhaZeroGame.Instance.Tracer(muzzle,point);IlhaZeroGame.Instance.PlayEffect(0,muzzle);
    }
    public void Damage(float amount,IZActor attacker){if(!Alive)return;float absorbed=Mathf.Min(armor,amount*.45f);armor-=absorbed;hp=Mathf.Max(0,hp-(amount-absorbed));if(hp>0)return;if(attacker&&attacker!=this)attacker.kills++;cc.enabled=false;EndVehicle();Play("death");if(fallback)fallback.transform.localRotation=Quaternion.Euler(90,0,0);}
}
