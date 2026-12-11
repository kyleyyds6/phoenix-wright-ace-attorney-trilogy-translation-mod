using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.UI;

namespace PwaatBilingual {
    internal sealed class ScriptIndex {
        internal byte[] Hash;
        internal int[] Ranges;
        internal int Find(int cursor) {
            int low=0, high=Ranges.Length/4-1;
            while (low<=high) {
                int middle=(low+high)/2, i=middle*4;
                if (cursor<Ranges[i]) high=middle-1;
                else if (cursor>Ranges[i+1]) low=middle+1;
                else return i;
            }
            return -1;
        }
        internal static Dictionary<string,ScriptIndex> Load() {
            var result=new Dictionary<string,ScriptIndex>(StringComparer.OrdinalIgnoreCase);
            using (var r=new BinaryReader(typeof(ScriptIndex).Assembly.GetManifestResourceStream("index.bin"))) {
                if (Encoding.ASCII.GetString(r.ReadBytes(4))!="PWBI") throw new InvalidDataException();
                int files=r.ReadInt32();
                for (int f=0; f<files; ++f) {
                    string name=Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
                    var entry=new ScriptIndex();
                    entry.Hash=r.ReadBytes(32);
                    entry.Ranges=new int[4*r.ReadInt32()];
                    for(int i=0;i<entry.Ranges.Length;i++) entry.Ranges[i]=r.ReadInt32();
                    result.Add(name,entry);
                }
            }
            return result;
        }
        internal bool Matches(string path) {
            using(var hash=SHA256.Create())
            using(var f=File.OpenRead(path))
                return Convert.ToBase64String(hash.ComputeHash(f))==Convert.ToBase64String(Hash);
        }
    }

    public sealed class Toggle : MonoBehaviour {
        private static Dictionary<string,ScriptIndex> scripts;
        private static readonly string[] fonts={"Microsoft YaHei","SimHei","Noto Sans CJK SC","Arial Unicode MS","Arial"};
        private static Font font;
        private messageBoardCtrl board;
        private bool alternate;
        private string loadedPath;
        private ScriptIndex source;
        private byte[] target;
        private int dataStart, lastRange=-1;
        private Text overlay;
        private readonly List<CanvasGroup> masks=new List<CanvasGroup>();
        private static MessageWork lastWork;
        private static uint lastWord;
        private static MdtData lastData;
        private string notice;
        private float noticeUntil;

        public static void Attach(messageBoardCtrl owner) {
            if (!owner.GetComponent<Toggle>()) owner.gameObject.AddComponent<Toggle>().board=owner;
        }
        public static void Printed(MessageWork work) {
            lastWork=work;
            lastWord=work.mdt_index;
            lastData=work.mdt_data;
        }
        private bool stickPressed;
        private void OnEnable() {
            InControl.InputManager.OnUpdate += ReadStickButton;
        }
        private void ReadStickButton(ulong tick, float deltaTime) {
            var device = InControl.InputManager.ActiveDevice;
            if (device.IsAttached && device.LeftStickButton.WasPressed) stickPressed = true;
        }
        private void OnDisable() {
            InControl.InputManager.OnUpdate -= ReadStickButton;
            stickPressed = false;
            Hide();
        }
        private void OnDestroy() {
            Hide();
            foreach(var group in masks) if(group) Destroy(group);
            if(overlay) Destroy(overlay.gameObject);
        }
        private void Hide() {
            if (overlay && overlay.gameObject.activeSelf) overlay.gameObject.SetActive(false);
            foreach(var group in masks) if(group && group.alpha!=1f) group.alpha=1f;
        }
        private void Notify(string message) { notice=message; noticeUntil=Time.unscaledTime+2.4f; }
        private void OnGUI() {
            if(notice!=null && Time.unscaledTime<noticeUntil) GUI.Box(new Rect(12,12,310,32),notice);
        }
        private void LateUpdate() {
            bool pressed = Application.isFocused && (Input.GetKeyDown(KeyCode.F8) || stickPressed);
            stickPressed = false;
            if (!alternate && !pressed) return;
            try { UpdateDisplay(pressed); }
            catch(Exception ex) {
                alternate=false; loadedPath=null; Hide();
                Debug.LogWarning("[PwaatBilingual] "+ex);
                Notify("Could not read the dialogue. See Player log.");
            }
        }
        private void UpdateDisplay(bool pressed) {
            if (alternate && pressed) { alternate=false; Hide(); return; }
            if (!board || !board.body_active || board.line_list==null || board.line_list.Count==0) { Hide(); return; }
            Text first=board.line_list[0];
            bool visible=false;
            foreach(var line in board.line_list)
                if(line && line.gameObject.activeInHierarchy && !String.IsNullOrEmpty(line.text) && line.color.a>0.01f) visible=true;
            if(!visible) { Hide(); return; }
            MessageWork work=MessageSystem.GetActiveMessageWork();
            if(work==null) { Hide(); return; }
            MessageWork owner=work.mdt_datas_index_==0 ? GSStatic.message_work_ : GSStatic.message_work_2_;
            string path=owner.mdt_path;
            if(String.IsNullOrEmpty(path)) { Hide(); return; }
            path=path.Replace('\\','/').TrimStart('/');
            if(loadedPath!=path) LoadScript(path);
            uint cursor=(lastWork==work && lastData==work.mdt_data && lastWord<=work.mdt_index &&
                lastWord>=work.mdt_index_top && work.mdt_index-lastWord<64) ? lastWord : work.mdt_index;
            int i=source==null ? -1 : source.Find((int)cursor);
            if (i<0) {
                Hide();
                if(pressed) Notify("No matching English / Chinese page.");
                return;
            }
            if(!overlay) CreateOverlay(first);
            if(i!=lastRange) {
                overlay.text=ReadText(source.Ranges[i+2],source.Ranges[i+3],path);
                lastRange=i;
            }
            if(String.IsNullOrEmpty(overlay.text)) { Hide(); return; }
            alternate=true;
            var rect=overlay.rectTransform;
            var original=first.rectTransform;
            float spacing=board.line_list.Count>1 ? Mathf.Abs(original.localPosition.y-board.line_list[1].rectTransform.localPosition.y) : first.fontSize*1.3f;
            float height=spacing*(first.fontSize>=60 ? 2 : 3);
            rect.sizeDelta=new Vector2(Mathf.Min(original.rect.width,1500f),height);
            rect.localPosition=new Vector3(0,original.localPosition.y+original.rect.height/2-height/2,original.localPosition.z);
            overlay.color=new Color(1,1,1,first.color.a);
            overlay.resizeTextMaxSize=first.fontSize;
            foreach(var group in masks) if(group && group.alpha!=0f) group.alpha=0f;
            if(!overlay.gameObject.activeSelf) overlay.gameObject.SetActive(true);
        }
        private void CreateOverlay(Text first) {
            var go=new GameObject("Bilingual dialogue",typeof(RectTransform),typeof(Text));
            go.transform.SetParent(first.transform.parent,false);
            overlay=go.GetComponent<Text>();
            overlay.raycastTarget=false;
            overlay.supportRichText=false;
            if(!font) font=Font.CreateDynamicFontFromOSFont(fonts,54);
            overlay.font=font ? font : first.font;
            overlay.alignment=TextAnchor.MiddleLeft;
            overlay.resizeTextForBestFit=true;
            overlay.resizeTextMinSize=12;
            overlay.rectTransform.localScale=first.rectTransform.localScale;
            foreach(var line in board.line_list) if(line) masks.Add(line.gameObject.AddComponent<CanvasGroup>());
        }
        private void LoadScript(string path) {
            source=null; target=null; loadedPath=path; lastRange=-1;
            if(scripts==null) scripts=ScriptIndex.Load();
            ScriptIndex index;
            if(!scripts.TryGetValue(path,out index)) return;
            bool chinese=path.EndsWith("_s.mdt",StringComparison.OrdinalIgnoreCase);
            string other=path.Substring(0,path.Length-6)+(chinese?"_u.mdt":"_s.mdt");
            string root=Application.streamingAssetsPath;
            string targetPath=Path.Combine(root,other);
            if(!index.Matches(Path.Combine(root,path)) || !scripts[other].Matches(targetPath)) return;
            target=decryptionCtrl.instance.load(targetPath);
            dataStart=4+4*BitConverter.ToUInt16(target,0);
            source=index;
        }
        private string ReadText(int begin,int end,string path) {
            var text=new StringBuilder();
            for(int pos=begin;pos<end;) {
                int code=BitConverter.ToUInt16(target,dataStart+2*pos++);
                if(code>128) {
                    char c=(char)(code-128);
                    if(c=='φ' || c=='　') c=' ';
                    if(path.EndsWith("_s.mdt") && c>=0xff01 && c<=0xff5e) c=(char)(c-0xfee0);
                    text.Append(c);
                    continue;
                }
                if(code==1 || code==2 || code==46) text.Append('\n');
                if(code==127) {
                    int key=BitConverter.ToUInt16(target,dataStart+2*pos);
                    text.Append(key<4 ? new string[]{"[A]","[B]","[X]","[R]"}[key] : "[*]");
                }
                int count=MessageSystem.code_proc_arg_count_table[code];
                switch(code) {
                    case 75: case 85: case 105: count=2; break;
                    case 93: case 94: count=1; break;
                    case 108: count=path.StartsWith("GS3/")?1:0; break;
                }
                pos+=count;
            }
            return text.ToString().Trim();
        }
    }
}
