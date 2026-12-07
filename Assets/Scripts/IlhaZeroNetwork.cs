using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

public sealed partial class IlhaZeroGame {
    [Serializable] class NetInput { public string type="input",name; public int skin,weapon=-1; public float x,z,yaw,pitch; public bool shoot,reload,heal,grenade,sprint,crouch,jump,vehicle,parachute; }
    [Serializable] class NetActor { public int id,skin,weapon,mag,reserve,medkits,grenades,kills,car; public float x,y,z,yaw,hp,armor; public bool moving,air; public string name; }
    [Serializable] class NetLoot { public int id,kind; public float x,z; }
    [Serializable] class NetVehicle { public int id; public float x,z,yaw; }
    [Serializable] class NetFrame { public string type,phase,message; public int self,winner; public float radius,time; public NetActor[] players; public NetLoot[] loot; public NetVehicle[] vehicles; }
    readonly Dictionary<int,IZActor> remoteActors=new Dictionary<int,IZActor>();
    readonly Dictionary<int,GameObject> remoteVehicles=new Dictionary<int,GameObject>();
    readonly Dictionary<int,GameObject> remoteLoot=new Dictionary<int,GameObject>();
    NetTransport network;
    float nextNet,onlineLastFrame; int networkWeapon=-1;
    bool queuedJump,queuedCrouch,queuedReload,queuedHeal,queuedGrenade,queuedVehicle;
    string onlinePhase="";
    void BeginOnline(){
        if(!int.TryParse(port,out int n)||n<1||n>65535||string.IsNullOrWhiteSpace(address)){status="IP/porta inválidos";return;}
        SaveSettings();mode=2;status="Conectando ao servidor...";
        network=new NetTransport(address.Trim(),n,JsonUtility.ToJson(new NetInput{type="hello",name=nickname,skin=skin,parachute=parachute}));
        onlineLastFrame=Time.realtimeSinceStartup;
    }
    void UpdateOnline(){
        if(network==null)return;
        while(network.Errors.TryDequeue(out string error)){status=error;}
        // Snapshots are complete; process only the most recent to avoid backlog.
        string latest=null;
        while(network.Frames.TryDequeue(out string line))latest=line;
        if(latest!=null){
            try{var frame=JsonUtility.FromJson<NetFrame>(latest);if(frame!=null&&frame.type=="snapshot"){ApplyFrame(frame);onlineLastFrame=Time.realtimeSinceStartup;}else if(frame!=null&&!string.IsNullOrEmpty(frame.message))status=frame.message;}catch(Exception e){status="Resposta inválida: "+e.Message;}
        }
        if(Time.realtimeSinceStartup-onlineLastFrame>10){status="Sem resposta do servidor. Volte ao lobby.";return;}
        if(!player||ended)return;
        ReadInput();pitch=Mathf.Clamp(pitch,-22,63);
        if(Input.GetKeyDown(KeyCode.Tab))inventory=!inventory;
        if(Input.GetKeyDown(KeyCode.Escape))settings=!settings;
        if(Input.GetKeyDown(KeyCode.E)&&!settings&&!inventory)queuedVehicle=true;
        if(!inventory&&!settings){queuedJump|=jump;queuedCrouch|=crouch;queuedReload|=reload;queuedHeal|=heal;queuedGrenade|=grenade;if(swap)networkWeapon=(player.WeaponIndex+1)%4;}
        if(Time.unscaledTime>=nextNet){
            nextNet=Time.unscaledTime+.05f;
            Vector3 move=Quaternion.Euler(0,yaw,0)*new Vector3(moveDelta.x,0,moveDelta.y);
            if(inventory||settings)move=Vector3.zero;
            var input=new NetInput{x=move.x,z=move.z,yaw=yaw,pitch=pitch,shoot=firing&&!inventory&&!settings,sprint=sprint,weapon=networkWeapon,jump=queuedJump,crouch=queuedCrouch,reload=queuedReload,heal=queuedHeal,grenade=queuedGrenade,vehicle=queuedVehicle};
            network.Send(JsonUtility.ToJson(input));networkWeapon=-1;queuedJump=queuedCrouch=queuedReload=queuedHeal=queuedGrenade=queuedVehicle=false;
        }
        day=elapsed;UpdateWeather();
    }
    void ApplyFrame(NetFrame f){
        if(f.players==null)return;
        onlinePhase=f.phase;elapsed=f.time;zoneRadius=f.radius;UpdateZone();
        if(f.vehicles!=null)foreach(var v in f.vehicles){if(!remoteVehicles.TryGetValue(v.id,out var car)){car=CreateVehicle(new Vector3(v.x,0,v.z));remoteVehicles[v.id]=car;}car.transform.SetPositionAndRotation(new Vector3(v.x,0,v.z),Quaternion.Euler(0,v.yaw,0));}
        var seen=new HashSet<int>();
        foreach(var r in f.players){
            seen.Add(r.id);
            if(!remoteActors.TryGetValue(r.id,out var a)||!a){a=SpawnActor(new Vector3(r.x,r.y,r.z),r.id==f.self,r.skin);remoteActors[r.id]=a;a.name=r.name;if(r.id==f.self)player=a;}
            a.ApplyRemote(r.x,r.y,r.z,r.yaw,r.hp,r.armor,r.weapon,r.mag,r.reserve,r.medkits,r.grenades,r.kills,r.moving,r.air,remoteVehicles.TryGetValue(r.car,out var vehicle)?vehicle:null);
        }
        var gone=new List<int>();foreach(var kv in remoteActors)if(!seen.Contains(kv.Key))gone.Add(kv.Key);
        foreach(int id in gone){var a=remoteActors[id];actors.Remove(a);if(a)Destroy(a.gameObject);remoteActors.Remove(id);}
        if(f.loot!=null){
            var ids=new HashSet<int>();foreach(var l in f.loot){ids.Add(l.id);if(!remoteLoot.ContainsKey(l.id)){var g=Block("Loot online",new Vector3(l.x,.5f,l.z),new Vector3(.45f,.4f,.45f),l.kind==0?Color.yellow:l.kind==1?Color.green:l.kind==2?Color.cyan:l.kind==3?Color.gray:Color.magenta);g.GetComponent<Collider>().enabled=false;remoteLoot[l.id]=g;}}
            gone.Clear();foreach(var kv in remoteLoot)if(!ids.Contains(kv.Key))gone.Add(kv.Key);foreach(int id in gone){Destroy(remoteLoot[id]);remoteLoot.Remove(id);}
        }
        status=f.phase=="waiting"?"Aguardando jogadores... "+f.players.Length+"/24":f.phase=="running"?"Partida online • "+f.players.Length+" conectados":"Partida encerrada";
        ended=f.phase=="finished";victory=f.winner==f.self;
    }
    void CloseNetwork(){if(network!=null){network.Dispose();network=null;}}
    sealed class NetTransport:IDisposable {
        public readonly ConcurrentQueue<string> Frames=new ConcurrentQueue<string>(), Errors=new ConcurrentQueue<string>();
        readonly ConcurrentQueue<string> outgoing=new ConcurrentQueue<string>();
        readonly TcpClient client=new TcpClient(); volatile bool closed; Thread worker;
        public NetTransport(string host,int port,string hello){
            outgoing.Enqueue(hello);worker=new Thread(()=>Run(host,port)){IsBackground=true};worker.Start();
        }
        public void Send(string data){if(!closed&&outgoing.Count<8)outgoing.Enqueue(data);}
        void Run(string host,int port){
            try{
                var pending=client.BeginConnect(host,port,null,null);
                using(var wait=pending.AsyncWaitHandle){if(!wait.WaitOne(6000))throw new IOException("Tempo de conexão esgotado");}
                client.EndConnect(pending);client.NoDelay=true;client.SendTimeout=2000;
                using(var stream=client.GetStream()){
                    byte[] bytes=new byte[8192];var buffer=new MemoryStream();
                    while(!closed){
                        while(outgoing.TryDequeue(out string msg)){var b=Encoding.UTF8.GetBytes(msg+"\n");stream.Write(b,0,b.Length);}
                        if(client.Client.Poll(1000,SelectMode.SelectRead)&&client.Available==0)throw new IOException("Servidor encerrou a conexão");
                        if(stream.DataAvailable){
                            int n=stream.Read(bytes,0,bytes.Length);if(n<=0)break;
                            for(int i=0;i<n;i++){
                                if(bytes[i]==10){if(Frames.Count>4)Frames.TryDequeue(out _);Frames.Enqueue(Encoding.UTF8.GetString(buffer.ToArray()));buffer.SetLength(0);}
                                else{buffer.WriteByte(bytes[i]);if(buffer.Length>262144)throw new IOException("Mensagem muito grande");}
                            }
                        }else Thread.Sleep(8);
                    }
                }
            }catch(Exception e){if(!closed)Errors.Enqueue("Conexão: "+e.Message);}
            finally{closed=true;client.Close();}
        }
        public void Dispose(){closed=true;client.Close();}
    }
}
