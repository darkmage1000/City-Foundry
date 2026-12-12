using System.Collections.Generic;
using UnityEngine;
using static CityFoundry.MapMesh;

namespace CityFoundry
{
    internal sealed partial class RoadHud
    {
        static readonly int[] TrayColors={0xffc567,0x72df95,0x78c6ff,0xee9261,0xc4abff};
        static readonly Color Slate=Tint(0x2d4b65), Hover=Tint(0x406886), Mist=Tint(0xe2ebf3);
        static Rect FindButton=>new(PlanButton.xMax+5,Treasury.y,94,31);
        static Rect TrialButton=>new(FindButton.xMax+5,Treasury.y,94,31);
        GUIStyle field,subtle,nav,navActive,headline,muted,accentTitle;
        readonly Dictionary<(GUIStyle,int),GUIStyle> scaledText=new();
        readonly GUIContent measure=new();
        string expanded;
        public static bool ReadingLens;
        float stillSince;
        Vector2 lensAnchor;
        void InitTheme()
        {
            subtle=Text(13,Tint(0x47627a));
            muted=Text(13,Tint(0xc1d4e3));
            nav=Text(15,Paper,true);
            navActive=Text(15,Ink,true);
            headline=Text(25,Ink,true);
            accentTitle=Text(17,Mint,true);
            field=new GUIStyle(GUI.skin.textField) {fontSize=15,alignment=TextAnchor.MiddleLeft,
                padding=new RectOffset(10,10,2,2),border=new RectOffset(),clipping=TextClipping.Clip};
            foreach (var state in new[]{field.normal,field.hover,field.active,field.focused,field.onNormal,field.onHover,field.onActive,field.onFocused})
            {
                state.background=null; state.textColor=Ink;
            }
        }
        static void Fill(Rect r,Color c,float radius=0)
        {
            if (Event.current.type!=EventType.Repaint || r.width<=0 || r.height<=0) return;
            GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,radius);
        }
        static void Box(Rect r,Color c)
        {
            if (Event.current.type!=EventType.Repaint) return;
            bool panel=r.width>=80 && r.height>=30 && (c==Paper || c==Ink);
            if (panel && r.width>120 && (r.height>=48 || c==Ink)) Fill(new Rect(r.x,r.y+3,r.width,r.height),new Color(.03f,.08f,.16f,.23f),9);
            Fill(r,c,panel?8:r.height>=19 && r.width>=19 && r.width<W?5:0);
        }
        static void ButtonSurface(Rect r,bool selected)
        {
            bool hot=r.Contains(Event.current.mousePosition) && GUI.enabled;
            Fill(r,selected?(hot?Tint(0x8cefd9):Mint):hot?Hover:Slate,6);
            if (hot) Fill(new Rect(r.x+6,r.yMax-2,r.width-12,2),selected?Tint(0x168675):Mint);
        }
        bool ToolButton(Rect rect,string label,bool selected)
        {
            ButtonSurface(rect,selected);
            Caption(new Rect(rect.x+4,rect.y,rect.width-8,rect.height),label,selected?buttonDark:buttonLight);
            if (!GUI.Button(rect,GUIContent.none,GUIStyle.none)) return false;
            CitySound.Tap();
            return true;
        }
        string InputField(Rect r,string value,int max)
        {
            Fill(r,r.Contains(Event.current.mousePosition)?Tint(0x378e9a):Tint(0x9ab3c7),6);
            Fill(new Rect(r.x+1,r.y+1,r.width-2,r.height-2),Color.white,5);
            var color=GUI.skin.settings.cursorColor;
            GUI.skin.settings.cursorColor=Ink;
            string result=GUI.TextField(r,value,max,field);
            GUI.skin.settings.cursorColor=color;
            return result;
        }
        GUIStyle Sized(GUIStyle original,int size)
        {
            if (original.fontSize==size) return original;
            if (!scaledText.TryGetValue((original,size),out var style))
                scaledText[(original,size)]=style=new GUIStyle(original){fontSize=size};
            return style;
        }
        void Caption(Rect r,string value,GUIStyle style)
        {
            if (Event.current.type!=EventType.Repaint || string.IsNullOrEmpty(value) || r.width<=0) return;
            measure.text=value;
            if (ReadingLens && r.Contains(Event.current.mousePosition) && Time.unscaledTime-stillSince>.2f) expanded=value;
            float width=style.CalcSize(measure).x;
            if (width>r.width)
            {
                // Respect multi-line explanations. Fit dense table cells and let the
                // player hover over long names for a full-size, wrapped reading.
                int size=style.fontSize;
                if (r.height<2*style.lineHeight || style.CalcHeight(measure,r.width)>r.height)
                {
                    if (r.height<2*style.lineHeight)
                        size=Mathf.Clamp(Mathf.FloorToInt(size*(r.width-1)/width),Mathf.Min(11,size),size);
                    while (size>11 && Sized(style,size).CalcHeight(measure,r.width)>r.height) size--;
                    if (r.Contains(Event.current.mousePosition) && (size<=12 || size<style.fontSize-1)) expanded=value;
                    style=Sized(style,size);
                    if (style.CalcHeight(measure,r.width)>r.height && r.height<2*style.lineHeight)
                    {
                        if (r.Contains(Event.current.mousePosition)) expanded=value;
                        int low=0,high=value.Length;
                        while (low<high)
                        {
                            int mid=(low+high+1)/2;
                            measure.text=value.Substring(0,mid)+"…";
                            if (style.CalcSize(measure).x<=r.width-1) low=mid; else high=mid-1;
                        }
                        measure.text=value.Substring(0,low)+"…";
                    }
                }
            }
            GUI.Label(r,measure,style);
        }
        public void Toast(string text)
        {
            Init();
            if (Event.current.type!=EventType.Repaint) return;
            var old=GUI.matrix; GUI.matrix=Matrix4x4.Scale(new Vector3(Scale,Scale,1));
            measure.text=text;
            float width=Mathf.Min(W-80,buttonLight.CalcSize(measure).x+44);
            var r=new Rect((W-width)/2,Planning==PlanningView.Closed || MapPlanning?H-148:12,width,36);
            Box(r,Ink); Fill(new Rect(r.x+6,r.y+7,4,22),Mint,2);
            Caption(new Rect(r.x+15,r.y,r.width-26,r.height),text,buttonLight);
            GUI.matrix=old;
        }
        void DrawExpanded()
        {
            if (Event.current.type!=EventType.Repaint) return;
            var p=Event.current.mousePosition;
            if (ReadingLens && (p-lensAnchor).sqrMagnitude>36)
            { stillSince=Time.unscaledTime; lensAnchor=p; expanded=null; }
            if (string.IsNullOrEmpty(expanded)) return;
            measure.text=expanded;
            var font=ReadingLens?Sized(nav,22):nav;
            float w=Mathf.Min(ReadingLens?650:490,font.CalcSize(measure).x+30);
            float height=font.CalcHeight(measure,w-20)+18;
            var box=new Rect(Mathf.Clamp(p.x+10,6,W-w-6),p.y+height+23>H?p.y-height-10:p.y+18,w,height);
            Fill(new Rect(box.x-2,box.y-2,box.width+4,box.height+4),Mint,9);
            Fill(box,Ink,7);
            GUI.Label(new Rect(box.x+10,box.y+8,w-20,height-16),measure,font);
            expanded=null;
        }
    }
}
