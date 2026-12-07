using UnityEngine;

public sealed partial class IlhaZeroGame {
    Texture2D recoveredGround, recoveredNormal, recoveredRoad, recoveredLobby;
    bool recoveredLobbyChecked;
    void DrawRecoveredLobbyArt() {
        if(!recoveredLobbyChecked){recoveredLobbyChecked=true;recoveredLobby=Resources.Load<Texture2D>("Recovered/art/costa-lobby");}
        if(!recoveredLobby)return;
        GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),recoveredLobby,ScaleMode.ScaleAndCrop);
        Color old=GUI.color; GUI.color=new Color(0,0,0,.65f); GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),Texture2D.whiteTexture); GUI.color=old;
    }
    Material recoveredGroundMaterial, recoveredRoadMaterial;
    void ApplyRecoveredSurface(GameObject go, MapBlock b) {
        if (b.name != "Solo" && !b.name.StartsWith("Estrada")) return;
        var renderer = go.GetComponent<Renderer>();
        if (!renderer) return;
        bool ground = b.name == "Solo";
        if (ground && !recoveredGroundMaterial) {
            recoveredGround = Resources.Load<Texture2D>("Recovered/art/pbr/ground-albedo");
            recoveredNormal = Resources.Load<Texture2D>("Recovered/art/pbr/ground-normal");
            if (!recoveredGround) return;
            recoveredGroundMaterial = Mat(Color.white);
            recoveredGroundMaterial.mainTexture = recoveredGround;
            recoveredGroundMaterial.mainTextureScale = new Vector2(45,45);
            if (recoveredNormal && recoveredGroundMaterial.HasProperty("_BumpMap")) {
                recoveredGroundMaterial.SetTexture("_BumpMap",recoveredNormal);
                recoveredGroundMaterial.EnableKeyword("_NORMALMAP");
            }
        } else if (!ground && !recoveredRoadMaterial) {
            recoveredRoad = Resources.Load<Texture2D>("Recovered/models/expansion/road");
            if (!recoveredRoad) return;
            recoveredRoadMaterial = Mat(Color.white);
            recoveredRoadMaterial.mainTexture = recoveredRoad;
            recoveredRoadMaterial.mainTextureScale = new Vector2(b.w/5f,b.d/5f);
        }
        var material = ground ? recoveredGroundMaterial : recoveredRoadMaterial;
        if(material) renderer.sharedMaterial = material;
    }
    void ApplyRecoveredSky() {
        var sky = Resources.Load<Material>("RecoveredSky");
        if (sky) RenderSettings.skybox = sky;
        // Visual landmarks outside the collision boundary: never alter the LAN map.
        AddRecoveredLandmark("models/military/abandoned", new Vector3(-91,0,30), 14);
        AddRecoveredLandmark("models/expansion/hangar", new Vector3(90,0,-35), 22);
        AddRecoveredLandmark("models/expansion/clock", new Vector3(-25,0,92), 14);
        AddRecoveredLandmark("models/expansion/warehouse", new Vector3(36,0,92), 16);
    }
    void AddRecoveredLandmark(string path, Vector3 pos, float width) {
        var prefab = Resources.Load<GameObject>("Recovered/"+path);
        if(!prefab) return;
        var obj=Instantiate(prefab,pos,Quaternion.identity);
        var renderers=obj.GetComponentsInChildren<Renderer>();
        if(renderers.Length==0){Destroy(obj);return;}
        Bounds bounds=renderers[0].bounds;
        foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
        float size=Mathf.Max(bounds.size.x,bounds.size.z);
        if(size<.01f){Destroy(obj);return;}
        obj.transform.localScale*=width/size;
        bounds=renderers[0].bounds;
        foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
        obj.transform.position+=new Vector3(pos.x-bounds.center.x,pos.y-bounds.min.y,pos.z-bounds.center.z);
        foreach(var collider in obj.GetComponentsInChildren<Collider>())collider.enabled=false;
    }
}
