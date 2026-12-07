using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class IlhaZeroGame {
    [Serializable] public class Island { public MapBlock[] blocks; public SpawnPoint[] vehicles; }
    [Serializable] public class MapBlock { public string name,color; public float x,y,z,w,h,d; public bool solid; }
    [Serializable] public class SpawnPoint { public float x,z; }
    Island island;
    int mode, skin, weather, fps=60, botCount=12;
    bool inventory, settings, parachute=true;
    string address="192.168.1.100", port="7777", nickname="Operador", status="";
    float sensitivity=1, nextTrainingReset;
    ParticleSystem rain; AudioSource audioSource;
    AudioClip[] effects;
    readonly List<GameObject> vehicles=new List<GameObject>();
    public int SelectedSkin=>skin;
    public void ApplyRecoil(int w){pitch=Mathf.Clamp(pitch-(w==2?2.4f:w==3?3: .7f),-22,63);yaw+=UnityEngine.Random.Range(-.45f,.45f);}
    void BuildIsland(){
        var asset=Resources.Load<TextAsset>("IslandMap"); if(!asset){Debug.LogError("IslandMap ausente");return;}
        island=JsonUtility.FromJson<Island>(asset.text);
        if(island==null||island.blocks==null||island.vehicles==null)throw new InvalidOperationException("IslandMap invalido");
        var sea=Block("Mar exterior",new Vector3(0,-1.05f,0),new Vector3(800,.2f,800),new Color(.12f,.33f,.42f));
        sea.GetComponent<Collider>().enabled=false;
        foreach(var b in island.blocks){
            Color color;if(!ColorUtility.TryParseHtmlString("#"+b.color,out color))color=Color.gray;
            var go=Block(b.name,new Vector3(b.x,b.y,b.z),new Vector3(b.w,b.h,b.d),color);
            if(!b.solid){go.GetComponent<Collider>().enabled=false;}
            ApplyRecoveredSurface(go,b);
        }
    }
    void InitExpansion(){
        skin=Mathf.Clamp(PlayerPrefs.GetInt("iz.skin",0),0,3);
        fps=Mathf.Clamp(PlayerPrefs.GetInt("iz.fps",60),30,120);
        sensitivity=Mathf.Clamp(PlayerPrefs.GetFloat("iz.sens",1),.4f,2);
        address=PlayerPrefs.GetString("iz.host",address); nickname=PlayerPrefs.GetString("iz.name",nickname);
        Application.targetFrameRate=fps;
        cam.transform.SetPositionAndRotation(new Vector3(16,15,-21),Quaternion.Euler(26,-33,0));
        try { ApplyRecoveredSky(); } catch(Exception ex){Debug.LogWarning("Arte opcional indisponivel: "+ex);}
        try {
            audioSource=gameObject.AddComponent<AudioSource>();
            effects=new[]{MakeSound("Tiro",.12f,0),MakeSound("Explosão",.65f,1),MakeSound("Cura",.30f,2)};
        } catch(Exception ex){effects=null;Debug.LogWarning("Audio opcional indisponivel: "+ex);}
        try { var g=new GameObject("Chuva");rain=g.AddComponent<ParticleSystem>();var main=rain.main;main.loop=true;main.startLifetime=1.1f;main.startSpeed=20;main.startSize=.035f;main.maxParticles=700;main.simulationSpace=ParticleSystemSimulationSpace.World;
        var em=rain.emission;em.rateOverTime=0;var shape=rain.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(24,.1f,24);g.transform.rotation=Quaternion.Euler(90,0,0);
        var renderer=rain.GetComponent<ParticleSystemRenderer>();if(renderer){renderer.renderMode=ParticleSystemRenderMode.Stretch;renderer.lengthScale=4;renderer.sharedMaterial=Mat(new Color(.65f,.75f,.85f),true);rain.Play();}
        } catch(Exception ex){Debug.LogWarning("Chuva indisponivel: "+ex);if(rain)Destroy(rain.gameObject);rain=null;}
    }
    AudioClip MakeSound(string name,float duration,int kind){
        int n=Mathf.CeilToInt(22050*duration);var data=new float[n];var r=new System.Random(23+kind);
        for(int i=0;i<n;i++){float t=(float)i/22050,env=Mathf.Exp(-t/(duration*.21f));float noise=(float)(r.NextDouble()*2-1);
            data[i]=kind==2?Mathf.Sin(t*2*Mathf.PI*(480+700*t))*env*.2f: (noise*.55f+Mathf.Sin(t*2*Mathf.PI*(kind==0?140:48))*.45f)*env*.55f;}
        var clip=AudioClip.Create(name,n,1,22050,false);clip.SetData(data,0);return clip;
    }
    public void PlayEffect(int kind,Vector3 pos){if(effects==null||kind<0||kind>=effects.Length||!effects[kind])return;AudioSource.PlayClipAtPoint(effects[kind],pos,.65f);}
    void SaveSettings(){PlayerPrefs.SetInt("iz.skin",skin);PlayerPrefs.SetInt("iz.fps",fps);PlayerPrefs.SetFloat("iz.sens",sensitivity);PlayerPrefs.SetString("iz.host",address);PlayerPrefs.SetString("iz.name",nickname);PlayerPrefs.Save();Application.targetFrameRate=fps;}
    void StartOffline(bool training){
        SaveSettings();mode=training?3:1;elapsed=0;ended=false;
        player=SpawnActor(Vector3.zero,true);
        if(!training&&parachute)player.BeginAir();
        int count=training?6:botCount;
        for(int i=0;i<count;i++){float a=i*Mathf.PI*2/count;Vector3 pos=training?new Vector3((i-2.5f)*4,0,18):new Vector3(Mathf.Cos(a)*48,0,Mathf.Sin(a)*48);
            for(int attempt=0;attempt<16&&Physics.CheckSphere(pos+Vector3.up*.75f,.55f);attempt++)pos+=new Vector3(.8f,0,.6f);
            SpawnActor(pos,false);
        }
        for(int i=0;i<100;i++)SpawnLoot(new Vector3(Range(-67,67),.5f,Range(-67,67)),i%5);
        foreach(var v in island.vehicles)vehicles.Add(CreateVehicle(new Vector3(v.x,0,v.z)));
        if(training){player.reserve=500;player.medkits=10;}
    }
    void ResetTrainingTargets(){
        for(int i=actors.Count-1;i>=0;i--){var a=actors[i];if(a!=player&&!a.Alive){Vector3 pos=a.transform.position;actors.RemoveAt(i);Destroy(a.gameObject);SpawnActor(pos,false);}}
    }
    GameObject CreateVehicle(Vector3 pos){
        var g=new GameObject("Viatura");g.transform.position=pos;
        void Part(string n,Vector3 p,Vector3 size,Color c,PrimitiveType type=PrimitiveType.Cube){
            var a=Block(n,pos+p,size,c,type);a.GetComponent<Collider>().enabled=false;a.transform.SetParent(g.transform,true);
            if(type==PrimitiveType.Cylinder)a.transform.localRotation=Quaternion.Euler(0,0,90);
        }
        Part("Chassi",new Vector3(0,.45f,0),new Vector3(1.75f,.55f,3),new Color(.20f,.28f,.19f));
        Part("Cabine",new Vector3(0,1.0f,-.1f),new Vector3(1.35f,.65f,1.2f),new Color(.22f,.32f,.31f));
        foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})Part("Roda",new Vector3(x*.88f,.35f,z*.95f),new Vector3(.65f,.18f,.65f),Color.black,PrimitiveType.Cylinder);
        return g;
    }
    void VehicleAction(){
        if(player==null||!player.Alive||player.Airborne)return;
        if(player.Driving){player.EndVehicle();return;}
        GameObject best=null;float dist=3;
        foreach(var v in vehicles){float d=Vector3.Distance(v.transform.position,player.transform.position);if(d<dist){best=v;dist=d;}}
        if(best)player.BeginVehicle(best);
    }
    bool UpdateExpansion(){
        if(Input.GetKeyDown(KeyCode.Tab))inventory=!inventory;
        if(Input.GetKeyDown(KeyCode.E))VehicleAction();
        if(Input.GetKeyDown(KeyCode.Escape)){if(inventory)inventory=false;else settings=!settings;}
        if(inventory||settings)return true;
        if(player.Airborne){firing=grenade=reload=swap=heal=false;}
        if(player.Driving){firing=grenade=jump=crouch=false;}
        return false;
    }
    void UpdateWeather(){
        float t=(day%240)/240f;float daylight=Mathf.Clamp01(.5f+.65f*Mathf.Sin(t*Mathf.PI*2+1.5f));
        sun.transform.rotation=Quaternion.Euler(15+daylight*65,-35+day*1.5f,0);
        sun.intensity=.13f+daylight*1.05f;
        RenderSettings.ambientLight=Color.Lerp(new Color(.13f,.17f,.26f),new Color(.56f,.59f,.54f),daylight);
        weather=(int)(day/65)%3;RenderSettings.fogColor=Color.Lerp(new Color(.10f,.15f,.24f),new Color(.65f,.72f,.75f),daylight);
        RenderSettings.fogStartDistance=weather==0?65:weather==1?20:8;RenderSettings.fogEndDistance=weather==0?170:weather==1?100:55;
        if(rain&&player){rain.transform.position=player.transform.position+Vector3.up*16;var em=rain.emission;em.rateOverTime=weather==1?450:0;}
    }
    void DrawLobby(){
        GUI.skin.label.fontSize=Mathf.Max(13,Screen.height/34);GUI.skin.button.fontSize=GUI.skin.label.fontSize;GUI.skin.box.fontSize=GUI.skin.label.fontSize;
        DrawRecoveredLobbyArt();
        GUI.Box(R(.12f,.06f,.76f,.88f),"ILHA ZERO  /  OPERAÇÃO REALISTA");
        GUI.Label(R(.17f,.15f,.31f,.06f),"Operador:");nickname=GUI.TextField(R(.17f,.21f,.31f,.065f),nickname,24);
        GUI.Label(R(.17f,.30f,.31f,.06f),"Uniforme: "+new[]{"Selva","Deserto","Urbano","Ártico"}[skin]);
        if(GUI.Button(R(.17f,.36f,.14f,.075f),"Anterior"))skin=(skin+3)%4;
        if(GUI.Button(R(.33f,.36f,.15f,.075f),"Próximo"))skin=(skin+1)%4;
        GUI.Label(R(.17f,.46f,.31f,.06f),"Bots: "+botCount);botCount=Mathf.RoundToInt(GUI.HorizontalSlider(R(.17f,.52f,.31f,.04f),botCount,4,24));
        parachute=GUI.Toggle(R(.17f,.58f,.31f,.065f),parachute," Salto de paraquedas");
        GUI.Label(R(.17f,.66f,.31f,.065f),"FPS: "+fps);
        if(GUI.Button(R(.17f,.73f,.31f,.075f),"Alterar FPS"))fps=fps==30?60:fps==60?90:fps==90?120:30;
        GUI.Label(R(.52f,.15f,.31f,.06f),"Battle Royale / treinamento");
        GUI.enabled=mode==0;
        if(GUI.Button(R(.52f,.22f,.31f,.10f),"JOGAR OFFLINE"))StartOffline(false);
        if(GUI.Button(R(.52f,.34f,.31f,.085f),"TREINAMENTO"))StartOffline(true);
        GUI.Label(R(.52f,.46f,.31f,.06f),"Servidor próprio (IP / porta)");
        address=GUI.TextField(R(.52f,.52f,.21f,.065f),address,100);
        port=GUI.TextField(R(.74f,.52f,.09f,.065f),port,5);
        if(GUI.Button(R(.52f,.61f,.31f,.09f),"ENTRAR ONLINE"))BeginOnline();
        GUI.enabled=true;
        if(mode==2&&GUI.Button(R(.52f,.72f,.31f,.075f),"Cancelar conexão"))Restart();
        if(mode==0 && Resources.Load<GameObject>("Recovered/models/realista/ak47")) {
            string rifle=PlayerPrefs.GetString("iz.rifleVisual","scarl");
            if(GUI.Button(R(.52f,.72f,.15f,.075f),"Rifle: "+rifle.ToUpperInvariant())) PlayerPrefs.SetString("iz.rifleVisual",rifle=="scarl"?"ak47":rifle=="ak47"?"m4a1":"scarl");
            string carbine=PlayerPrefs.GetString("iz.carbineVisual","mp5a5");
            if(GUI.Button(R(.68f,.72f,.15f,.075f),"Arma: "+carbine.ToUpperInvariant())) PlayerPrefs.SetString("iz.carbineVisual",carbine=="mp5a5"?"vss":"mp5a5");
        }
        GUI.Label(R(.17f,.83f,.66f,.09f),status==""?"Mapa em migração • servidor independente • v0.2.2":status);
    }
    void DrawMiniMap(){
        if(inventory||settings||player==null)return;
        float size=Mathf.Min(Screen.width*.17f,Screen.height*.23f);
        Rect mapRect=new Rect(Screen.width*.02f,Screen.height*.30f,size,size);
        var old=GUI.color;
        GUI.color=new Color(.14f,.22f,.16f,.85f);GUI.DrawTexture(mapRect,Texture2D.whiteTexture);
        GUI.color=new Color(.6f,.62f,.60f,.7f);
        GUI.DrawTexture(new Rect(mapRect.center.x-1,mapRect.y,2,size),Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(mapRect.x,mapRect.center.y-1,size,2),Texture2D.whiteTexture);
        Vector2 Point(float x,float z)=>new Vector2(mapRect.x+(x+75)/150*size,mapRect.y+(75-z)/150*size);
        foreach(var b in island.blocks){if(!b.solid||b.y<.1f||b.name=="Limite")continue;var v=Point(b.x,b.z);GUI.DrawTexture(new Rect(v.x-1,v.y-1,2,2),Texture2D.whiteTexture);}
        GUI.color=new Color(.25f,.85f,1,.95f);
        for(int i=0;i<64;i++){float a=i*Mathf.PI*2/64;var p=Point(Mathf.Cos(a)*zoneRadius,Mathf.Sin(a)*zoneRadius);GUI.DrawTexture(new Rect(p.x-1,p.y-1,2,2),Texture2D.whiteTexture);}
        GUI.color=Color.white;var pos=Point(player.transform.position.x,player.transform.position.z);GUI.DrawTexture(new Rect(pos.x-3,pos.y-3,6,6),Texture2D.whiteTexture);
        GUI.color=old;
    }
    void DrawExpansion(){
        GUI.skin.button.fontSize=Mathf.Max(13,Screen.height/35);
        DrawMiniMap();
        GUI.Label(R(.02f,.15f,.42f,.06f),"Colete "+Mathf.CeilToInt(player.armor)+" | "+(weather==0?"Claro":weather==1?"Chuva":"Neblina")+(player.Airborne?" | PARAQUEDAS":""));
        if(GUI.Button(R(.65f,.02f,.15f,.075f),"MOCHILA"))inventory=!inventory;
        if(GUI.Button(R(.82f,.02f,.16f,.075f),"MENU"))settings=!settings;
        if(GUI.Button(R(.72f,.21f,.26f,.08f),player.Driving?"SAIR DA VIATURA":"USAR VIATURA")){if(mode==2)queuedVehicle=true;else VehicleAction();}
        if(mode==2)GUI.Label(R(.02f,.22f,.6f,.08f),status);
        if(inventory){
            GUI.Box(R(.23f,.17f,.54f,.65f),"INVENTÁRIO");
            for(int i=0;i<4;i++)if(GUI.Button(R(.27f,.24f+i*.095f,.29f,.075f),IZActor.WeaponNames[i]+(player.WeaponIndex==i?" ✓":""))){if(mode==2)networkWeapon=i;else player.SelectWeapon(i);}
            GUI.Label(R(.58f,.26f,.17f,.24f),"Munição "+player.reserve+"\nCuras "+player.medkits+"\nGranadas "+player.grenades+"\nColete "+Mathf.CeilToInt(player.armor));
            if(mode!=2&&GUI.Button(R(.58f,.52f,.16f,.08f),"Largar munição")&&player.reserve>=30){player.reserve-=30;SpawnLoot(player.transform.position+player.transform.forward*2+Vector3.up*.5f,0);}
            if(GUI.Button(R(.36f,.68f,.28f,.08f),"FECHAR"))inventory=false;
        }
        if(settings){
            GUI.Box(R(.23f,.19f,.54f,.62f),"PAUSA / OPÇÕES");
            GUI.Label(R(.29f,.29f,.42f,.06f),"Sensibilidade: "+sensitivity.ToString("0.0"));
            sensitivity=GUI.HorizontalSlider(R(.29f,.37f,.42f,.05f),sensitivity,.4f,2);
            if(GUI.Button(R(.29f,.44f,.42f,.09f),"FPS: "+fps)){fps=fps==30?60:fps==60?90:fps==90?120:30;Application.targetFrameRate=fps;}
            if(GUI.Button(R(.29f,.55f,.42f,.09f),"CONTINUAR")){settings=false;SaveSettings();}
            if(GUI.Button(R(.29f,.66f,.42f,.09f),"VOLTAR AO LOBBY"))Restart();
        }
    }
    void OnDestroy(){CloseNetwork();}
}
public sealed partial class IZActor {
    public static readonly string[] WeaponNames={"Rifle","Carabina","Escopeta","Precisão"};
    static readonly int[] Capacities={30,20,8,5};
    static readonly float[] FireIntervals={.15f,.24f,.72f,1.05f};
    static readonly float[] WeaponDamage={22,32,48,67};
    public int WeaponIndex=>weapon;
    public float armor;
    public bool Airborne{get;private set;}
    public bool Driving=>vehicle!=null;
    GameObject vehicle, canopy, weaponVisual;
    public bool Pickup(int kind){
        if(kind==0&&reserve<450){reserve=Mathf.Min(450,reserve+30);return true;}
        if(kind==1&&medkits<8){medkits++;return true;}
        if(kind==2&&grenades<6){grenades++;return true;}
        if(kind==3&&armor<100){armor=Mathf.Min(100,armor+35);return true;}
        if(kind==4&&hp<100){hp=Mathf.Min(100,hp+20);return true;}
        return false;
    }
    public void SelectWeapon(int index){if(index<0||index>=4||index==weapon||!Alive)return;storedMags[weapon]=mag;weapon=index;mag=storedMags[index];reloadUntil=0;EquipVisual();}
    public void ApplySkin(int index){
        Color[] palette={new Color(.40f,.51f,.34f),new Color(.43f,.38f,.29f),new Color(.27f,.33f,.42f),new Color(.55f,.55f,.52f)};
        Color col=palette[Mathf.Clamp(index,0,3)];
        // Distinct uniform accessory rather than replacing the entire textured rig.
        var marker=GameObject.CreatePrimitive(PrimitiveType.Cube);marker.name="Identificação do uniforme";
        marker.transform.SetParent(transform,false);marker.transform.localPosition=new Vector3(0,1.20f,-.22f);marker.transform.localScale=new Vector3(.36f,.24f,.12f);
        marker.GetComponent<Collider>().enabled=false;var mat=new Material(Shader.Find("Standard")??Shader.Find("Sprites/Default"));mat.color=col;marker.GetComponent<Renderer>().material=mat;
        if(fallback)fallback.GetComponent<Renderer>().material.color=col;
        if(model){var tint=Color.Lerp(Color.white,col,.32f);foreach(var renderer in model.GetComponentsInChildren<Renderer>()){
            var materials=renderer.sharedMaterials;
            for(int m=0;m<materials.Length;m++){var mat0=materials[m];if(!mat0)continue;var props=new MaterialPropertyBlock();renderer.GetPropertyBlock(props,m);
                if(mat0.HasProperty("_BaseColor"))props.SetColor("_BaseColor",mat0.GetColor("_BaseColor")*tint);
                if(mat0.HasProperty("_Color"))props.SetColor("_Color",mat0.GetColor("_Color")*tint);
                renderer.SetPropertyBlock(props,m);}
        }}
    }
    void EquipVisual(){
        if(weaponVisual)Destroy(weaponVisual);
        string[] names={"scarl","mp5a5","shotgun","awm"};
        var prefab=Resources.Load<GameObject>("Weapons/"+names[weapon]);
        if(human && weapon==0) { string variant=PlayerPrefs.GetString("iz.rifleVisual","scarl"); if(variant=="ak47"||variant=="m4a1"){var recovered=Resources.Load<GameObject>("Recovered/models/realista/"+variant);if(recovered)prefab=recovered;} }
        if(human && weapon==1 && PlayerPrefs.GetString("iz.carbineVisual","mp5a5")=="vss"){var recovered=Resources.Load<GameObject>("Recovered/models/realista/vss");if(recovered)prefab=recovered;}
        if(prefab){weaponVisual=Instantiate(prefab,transform);var rs=weaponVisual.GetComponentsInChildren<Renderer>();if(rs.Length>0){Bounds b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);float max=Mathf.Max(b.size.x,b.size.y,b.size.z);if(max>.001f)weaponVisual.transform.localScale*=.78f/max;}}
        else{weaponVisual=GameObject.CreatePrimitive(PrimitiveType.Cube);weaponVisual.transform.SetParent(transform,false);weaponVisual.transform.localScale=new Vector3(.11f,.15f,.65f);weaponVisual.GetComponent<Renderer>().material.color=new Color(.15f,.16f,.15f);}
        weaponVisual.transform.localPosition=new Vector3(.32f,1.15f,.33f);
        if(prefab)weaponVisual.transform.localRotation=Quaternion.Euler(0,180,0);
        foreach(var c in weaponVisual.GetComponentsInChildren<Collider>())c.enabled=false;
    }
    public void BeginAir(){
        if(!Alive)return;Airborne=true;cc.enabled=false;transform.position+=Vector3.up*42;
        ShowCanopy();
    }
    void ShowCanopy(){if(canopy)return;
        canopy=GameObject.CreatePrimitive(PrimitiveType.Sphere);canopy.name="Paraquedas";canopy.transform.SetParent(transform,false);canopy.transform.localPosition=Vector3.up*3.5f;canopy.transform.localScale=new Vector3(5,.8f,5);canopy.GetComponent<Collider>().enabled=false;canopy.GetComponent<Renderer>().material.color=new Color(.45f,.52f,.26f);
    }
    void MoveAir(Vector3 move,float facing){
        transform.rotation=Quaternion.Euler(0,facing,0);Vector3 pos=transform.position+(Vector3.ClampMagnitude(move,1)*7+Vector3.down*5.5f)*Time.deltaTime;
        pos.x=Mathf.Clamp(pos.x,-72,72);pos.z=Mathf.Clamp(pos.z,-72,72);
        if(Physics.Raycast(pos+Vector3.up*.2f,Vector3.down,out var hit,.5f,~(1<<2),QueryTriggerInteraction.Ignore)||pos.y<=.1f){pos.y=hit.collider?hit.point.y+.05f:.1f;Airborne=false;if(canopy)Destroy(canopy);transform.position=pos;cc.enabled=true;vertical=0;}else transform.position=pos;
        Play("jump_loop");
    }
    public void BeginVehicle(GameObject go){vehicle=go;cc.enabled=false;transform.position=go.transform.position+Vector3.up*.05f;cc.enabled=true;}
    public void EndVehicle(){vehicle=null;}
    void LateUpdate(){if(vehicle){vehicle.transform.SetPositionAndRotation(new Vector3(transform.position.x,0,transform.position.z),transform.rotation);}}
    public void ApplyRemote(float x,float y,float z,float facing,float health,float vest,int current,int ammo,int spare,int meds,int bombs,int score,bool moving,bool air,GameObject car){
        if(cc)cc.enabled=false;transform.SetPositionAndRotation(new Vector3(x,y,z),Quaternion.Euler(0,facing,0));
        bool switched=current!=weapon;if(switched&&current>=0&&current<4){weapon=current;EquipVisual();}
        if(human&&hp>0&&health>0&&!switched&&ammo<mag)IlhaZeroGame.Instance.PlayEffect(0,transform.position);
        hp=health;armor=vest;mag=ammo;reserve=spare;medkits=meds;grenades=bombs;kills=score;
        Airborne=air;vehicle=car;if(air)ShowCanopy();else if(canopy)Destroy(canopy);
        Play(hp<=0?"death":air?"jump_loop":moving?"walk":"idle");
    }
}
