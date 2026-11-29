using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

// World-space agent selector. Style affects response tone only, never evidence or interpretation rules.
[DisallowMultipleComponent]
public sealed class ConversationAgentPicker : MonoBehaviour
{
    enum ActionId { Open, Listener, Clarifier, Playful, Close }
    sealed class Hotspot { public ActionId action; public BoxCollider collider; public Renderer renderer; public TextMesh text; public Color lastColor; }
    static bool hooked;
    readonly List<Hotspot> items = new List<Hotspot>();
    readonly List<Material> materials = new List<Material>();
    PicoConversationOnDevice service;
    Transform root, panel, entry;
    Font font;
    Material shape, textMaterial;
    bool open, leftHeld, rightHeld, menuHeld;
    Hotspot gazeTarget;
    float gazeStart;
    const float GazeSeconds = 1.05f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetHook() { SceneManager.sceneLoaded -= SceneLoaded; hooked = false; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install() { if (!hooked) { SceneManager.sceneLoaded += SceneLoaded; hooked = true; } Attach(); }
    static void SceneLoaded(Scene scene, LoadSceneMode mode) { Attach(); }
    static void Attach()
    {
        foreach (var service in FindObjectsByType<PicoConversationOnDevice>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (service.GetComponent<ConversationAgentPicker>() == null) service.gameObject.AddComponent<ConversationAgentPicker>();
    }

    void Awake() { service = GetComponent<PicoConversationOnDevice>(); }
    void Update()
    {
        if (Camera.main == null || service == null) return;
        if (root == null && !Build()) return;
        PositionEntry();
        var left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        left.TryGetFeatureValue(CommonUsages.secondaryButton, out bool menu);
        if (menu && !menuHeld) { if (open) Close(); else Open(); }
        menuHeld = menu;
        var lh = ControllerRay(XRNode.LeftHand, ref leftHeld);
        var rh = ControllerRay(XRNode.RightHand, ref rightHeld);
        if (!lh && !rh) Gaze(); else { gazeTarget = null; }
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.F3)) { if (open) Close(); else Open(); }
        if (Input.GetKeyDown(KeyCode.Escape) && open) Close();
        if (Input.GetMouseButtonDown(0) && open)
        {
            var hit = Physics.Raycast(Camera.main.ScreenPointToRay(Input.mousePosition), out var info, 5f, ~0, QueryTriggerInteraction.Collide) ? items.Find(x=>x.collider==info.collider) : null;
            if (hit != null) Choose(hit.action);
        }
#endif
        Refresh();
    }

    bool Build()
    {
        TextMesh sample = null;
        foreach (var candidate in FindObjectsByType<TextMesh>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (candidate.font != null) { sample = candidate; if (candidate.font.name.IndexOf("Noto", StringComparison.OrdinalIgnoreCase) >= 0) break; }
        if (sample == null) return false;
        font = sample.font;
        var source = sample.GetComponent<Renderer>().sharedMaterial ?? font.material;
        textMaterial = Own(new Material(source) { name = "Agent picker text", renderQueue = 4022 });
        textMaterial.mainTexture = font.material.mainTexture;
        shape = Own(new Material(source) { name = "Agent picker cards", renderQueue = 4020 });
        shape.mainTexture = Texture2D.whiteTexture;
        if (shape.HasProperty("_OutlinePixels")) shape.SetFloat("_OutlinePixels", 0);

        root = new GameObject("Agent style selector").transform; root.SetParent(transform, false); root.gameObject.layer = gameObject.layer;
        entry = NewRoot("Agent style entry", root);
        AddButton(entry, ActionId.Open, Vector2.zero, new Vector2(.48f,.12f), "AI 风格 · 选择", .028f);
        panel = NewRoot("Choose an AI agent", root);
        Quad(panel, "Panel glass", Vector3.zero, new Vector2(1.72f,.95f), new Color(.025f,.052f,.085f,.97f), false);
        Label(panel, new Vector2(-.77f,.38f), "选择陪你交流的 Agent", .040f, 1.48f);
        Label(panel, new Vector2(-.77f,.27f), "只改变回应语气；AI 解读仍是待核实的假设。", .023f, 1.48f);
        AddButton(panel, ActionId.Listener, new Vector2(-.52f,-.02f), new Vector2(.48f,.39f), "倾听者\n温和接住感受\n适合慢慢表达", .027f);
        AddButton(panel, ActionId.Clarifier, new Vector2(0,-.02f), new Vector2(.48f,.39f), "澄清者\n区分事实与猜测\n提供开放问题", .027f);
        AddButton(panel, ActionId.Playful, new Vector2(.52f,-.02f), new Vector2(.48f,.39f), "轻松派\n善用温和比喻\n严肃时不玩笑", .027f);
        AddButton(panel, ActionId.Close, new Vector2(0,-.39f), new Vector2(.70f,.10f), "完成选择", .028f);
        entry.gameObject.SetActive(true); panel.gameObject.SetActive(false);
        return true;
    }

    bool ControllerRay(XRNode node, ref bool held)
    {
        var device = InputDevices.GetDeviceAtXRNode(node);
        if (!device.isValid || !device.TryGetFeatureValue(CommonUsages.devicePosition, out var position) || !device.TryGetFeatureValue(CommonUsages.deviceRotation, out var rotation)) { held = false; return false; }
        var space=Camera.main.transform.parent;
        var ray = new Ray(space!=null?space.TransformPoint(position):position,(space!=null?space.rotation*rotation:rotation)*Vector3.forward);
        bool hovering = Physics.Raycast(ray, out var hit, 5f, ~0, QueryTriggerInteraction.Collide);
        if (hovering)
        {
            var target = items.Find(x=>x.collider==hit.collider);
            if (target != null && device.TryGetFeatureValue(CommonUsages.triggerButton, out bool trigger) && trigger && !held) Choose(target.action);
        }
        bool value = false; device.TryGetFeatureValue(CommonUsages.triggerButton, out value); held = value;
        return hovering;
    }
    void Gaze()
    {
        if (!Physics.Raycast(Camera.main.transform.position, Camera.main.transform.forward, out var hit, 4f, ~0, QueryTriggerInteraction.Collide)) { gazeTarget=null; return; }
        var target=items.Find(x=>x.collider==hit.collider);if(target==null){gazeTarget=null;return;}
        if(target==null){gazeTarget=null;return;} if(gazeTarget!=target){gazeTarget=target;gazeStart=Time.unscaledTime;}
        else if(Time.unscaledTime-gazeStart>=GazeSeconds){Choose(target.action);gazeTarget=null;}
    }
    void Choose(ActionId action)
    {
        if(action==ActionId.Open){Open();return;} if(!open)return;
        if(action==ActionId.Close){Close();return;}
        if(!service.CanConfigureCredentials)return;
        service.SelectAgent(action==ActionId.Listener?PicoConversationOnDevice.AgentStyle.ReflectiveListener:action==ActionId.Clarifier?PicoConversationOnDevice.AgentStyle.ClearQuestioner:PicoConversationOnDevice.AgentStyle.PlayfulReframer);
        Close();
    }
    void Open(){if(!service.CanConfigureCredentials)return;open=true;panel.gameObject.SetActive(true);entry.gameObject.SetActive(false);Place(panel,new Vector3(.92f,.08f,1.85f));}
    void Close(){open=false;if(panel!=null)panel.gameObject.SetActive(false);if(entry!=null)entry.gameObject.SetActive(true);}
    void PositionEntry(){Place(entry,new Vector3(.98f,.42f,1.8f));}
    void Place(Transform t,Vector3 local){var cam=Camera.main.transform;t.position=cam.TransformPoint(local);t.rotation=Quaternion.LookRotation(t.position-cam.position,Vector3.up);t.localScale=Vector3.one;}
    void Refresh(){
        if(entry!=null){var h=items.Find(x=>x.action==ActionId.Open);if(h!=null)Set(h.text,"AI Agent · "+service.SelectedAgentLabel+"\n切换风格");}
        Mark(ActionId.Listener,"倾听者\n温和接住感受\n适合慢慢表达",PicoConversationOnDevice.AgentStyle.ReflectiveListener);
        Mark(ActionId.Clarifier,"澄清者\n区分事实与猜测\n提供开放问题",PicoConversationOnDevice.AgentStyle.ClearQuestioner);
        Mark(ActionId.Playful,"轻松派\n善用温和比喻\n严肃时不玩笑",PicoConversationOnDevice.AgentStyle.PlayfulReframer);
    }
    void Mark(ActionId id,string label,PicoConversationOnDevice.AgentStyle style){var h=items.Find(x=>x.action==id);if(h==null)return;bool selected=service.selectedAgent==style;Set(h.text,(selected?"✓ ":"")+label);var color=selected?new Color(.15f,.36f,.42f,1):new Color(.08f,.17f,.25f,1);if(h.renderer!=null&&h.lastColor!=color){h.renderer.material.color=color;h.lastColor=color;}}
    Transform NewRoot(string name,Transform parent){var t=new GameObject(name).transform;t.SetParent(parent,false);t.gameObject.layer=gameObject.layer;return t;}
    GameObject Quad(Transform parent,string name,Vector3 pos,Vector2 size,Color color,bool hit)
    {
        var child=NewRoot(name,parent);child.localPosition=pos;var mesh=new Mesh{name=name+" mesh"};mesh.vertices=new[]{new Vector3(-size.x/2,-size.y/2,0),new Vector3(size.x/2,-size.y/2,0),new Vector3(size.x/2,size.y/2,0),new Vector3(-size.x/2,size.y/2,0)};mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};mesh.triangles=new[]{0,2,1,0,3,2};mesh.colors=new[]{color,color,color,color};mesh.RecalculateBounds();var mf=child.gameObject.AddComponent<MeshFilter>();mf.sharedMesh=mesh;var mr=child.gameObject.AddComponent<MeshRenderer>();mr.sharedMaterial=shape;mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;mr.receiveShadows=false;if(hit){var bc=child.gameObject.AddComponent<BoxCollider>();bc.size=new Vector3(size.x,size.y,.04f);}return child.gameObject;
    }
    void AddButton(Transform parent,ActionId id,Vector2 center,Vector2 size,string value,float line)
    {
        var q=Quad(parent,id+" card",new Vector3(center.x,center.y,-.012f),size,id==ActionId.Close?new Color(.16f,.34f,.43f,1):new Color(.08f,.17f,.25f,1),true);var bc=q.GetComponent<BoxCollider>();var tm=Label(q.transform,Vector2.zero,value,line,size.x*.90f);tm.anchor=TextAnchor.MiddleCenter;tm.alignment=TextAlignment.Center;items.Add(new Hotspot{action=id,collider=bc,renderer=q.GetComponent<Renderer>(),text=tm});
    }
    TextMesh Label(Transform parent,Vector2 pos,string value,float line,float width)
    {
        var go=NewRoot("Label",parent);go.localPosition=new Vector3(pos.x,pos.y,-.025f);var tm=go.gameObject.AddComponent<TextMesh>();tm.font=font;tm.fontSize=96;tm.characterSize=.01f;tm.anchor=TextAnchor.UpperLeft;tm.alignment=TextAlignment.Left;tm.color=new Color(.94f,.97f,1,1);tm.lineSpacing=1.12f;go.GetComponent<Renderer>().sharedMaterial=textMaterial;Set(tm,value);float w=go.GetComponent<Renderer>().localBounds.size.x;if(w>width)tm.characterSize*=width/w;return tm;
    }
    void Set(TextMesh t,string value){if(t==null||t.text==value)return;font.RequestCharactersInTexture(value,96,FontStyle.Normal);t.text=value;if(textMaterial!=null)textMaterial.mainTexture=font.material.mainTexture;}
    T Own<T>(T m) where T:Material{materials.Add(m);return m;}
    void OnDestroy(){foreach(var m in materials)if(m!=null)Destroy(m);}
}
