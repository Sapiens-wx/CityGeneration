using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;
using System.Linq;
using Codice.Client.Common.FsNodeReaders;
using Codice.Client.Common;

public class PointVisualizer : EditorWindow
{
    public static PointVisualizer inst;
    List<Element> pointFields;
    List<Primitive> primitives;
    VisualElement pointFieldsContainer;
    [MenuItem("Window/PointVisualizer")]
    public static void ShowExample()
    {
        PointVisualizer wnd = GetWindow<PointVisualizer>();
        wnd.titleContent = new GUIContent("PointVisualizer");
        inst=wnd;
    }
    void OnEnable(){
        SceneView.duringSceneGui+=OnSceneGUI;
    }
    void OnDisable(){
        SceneView.duringSceneGui-=OnSceneGUI;
    }
    void OnSceneGUI(SceneView sceneView){
        foreach(Primitive p in primitives){
            Handles.color=p.color;
            switch(p.type){
                case DrawType.LinesStripe:
                    for(int i=p.points.Length-1;i>0;i-=2){
                        Handles.DrawLine(p.points[i],p.points[i-1]);
                    }
                    break;
                case DrawType.Lines:
                    for(int i=p.points.Length-1;i>0;--i){
                        Handles.DrawLine(p.points[i],p.points[i-1]);
                    }
                    break;
                case DrawType.Point:
                    for(int i=p.points.Length-1;i>-1;--i){
                        Handles.DrawWireCube(p.points[i], new Vector3(1,1,1));
                    }
                    break;
                case DrawType.Bounds:
                    for(int i=p.points.Length-1;i>0;i-=2){
                        Handles.DrawWireCube(p.points[i-1],p.points[i]*2);
                    }
                    break;
                case DrawType.XValue:
                    Handles.DrawLine(new Vector3(p.fValue,-1000,0),new Vector3(p.fValue,1000,0));
                    break;
                case DrawType.YValue:
                    Handles.DrawLine(new Vector3(-1000,p.fValue,0),new Vector3(1000,p.fValue,0));
                    break;
            }
        }
    }
    public void CreateGUI()
    {
        primitives=new List<Primitive>();
        inst=this;
        pointFields=new List<Element>();
        // Each editor window contains a root VisualElement object
        VisualElement root = rootVisualElement;

        // VisualElements objects can contain other VisualElement following a tree hierarchy
        Button addElement=new Button();
        addElement.text="+";
        addElement.clicked+=CreateElement;
        root.Add(addElement);

        pointFieldsContainer=new ScrollView();
        pointFieldsContainer.style.flexGrow=.5f;
        pointFieldsContainer.style.flexDirection=FlexDirection.Column;
        root.Add(pointFieldsContainer);
        
        // Create button
        Button button = new Button();
        button.name = "button";
        button.text = "DrawLine";
        button.clicked+=()=>{
            primitives.Clear();
            for(int i=0;i<pointFields.Count;++i){
                primitives.Add(new Primitive(pointFields[i]));
            }
        };
        root.Add(button);
    }
    void CreateElement(){
        pointFields.Add(new Element());
        pointFieldsContainer.Add(pointFields[^1].root);
    }
    void RemoveElement(Element e){
        pointFields.Remove(e);
        pointFieldsContainer.Remove(e.root);
    }
    static Vector3 String2V3(string input){
        input=input.Substring(1,input.Length-2);
        string[] components=input.Split(',');
        switch(components.Length){
            case 1: return new Vector3(float.Parse(components[0]),0,0);
            case 2: return new Vector3(float.Parse(components[0]),0,float.Parse(components[1]));
            default: return new Vector3(float.Parse(components[0]),float.Parse(components[1]),float.Parse(components[2]));
        }
    }
    public static Vector3[] String2List(string input){
        int pstart=-1, pend=-1;
        List<string> stringvs=new List<string>();
        for(int i=0;i<input.Length;++i){
            if(input[i]=='('){
                pstart=i;
            }
            else if(input[i]==')'){
                pend=i;
                stringvs.Add(input.Substring(pstart, pend-pstart+1));
            }
        }
        Vector3[] points=new Vector3[stringvs.Count];
        for(int i=stringvs.Count-1;i>-1;--i){
            points[i]=String2V3(stringvs[i]);
        }
        return points;
    }
    public class Element{
        public VisualElement root;
        public EnumField enumField,colorField;
        public TextField textField;
        public DrawType GetDrawType(){
            return (DrawType)enumField.value;
        }
        public string GetText(){
            return textField.text;
        }
        public Color GetColor(){
            return FromColorEnum((ColorEnum)colorField.value);
        }
        public Element(){
            root=new VisualElement();
            root.style.flexDirection=FlexDirection.Row;

            enumField=new EnumField();
            enumField.Init(DrawType.Point);
            enumField.style.flexGrow=2;
            root.Add(enumField);

            colorField=new EnumField();
            colorField.Init(ColorEnum.White);
            colorField.style.flexGrow=2;
            root.Add(colorField);

            textField=new TextField();
            textField.multiline=true;
            textField.style.maxWidth=200;
            textField.style.flexGrow=7;
            root.Add(textField);

            Button removeButton=new Button();
            removeButton.style.flexGrow=1;
            removeButton.text="x";
            removeButton.clicked+=()=>{PointVisualizer.inst.RemoveElement(this);};
            root.Add(removeButton);
        }
        public enum ColorEnum{
            White,
            Blue,
            Green,
            Red,
            Yellow,
            Purple,
            Cyan
        }
        static Color FromColorEnum(ColorEnum c){
            switch(c){
                case ColorEnum.Blue:
                    return Color.blue;
                case ColorEnum.White:
                    return Color.white;
                case ColorEnum.Green:
                    return Color.green;
                case ColorEnum.Red:
                    return Color.red;
                case ColorEnum.Yellow:
                    return Color.yellow;
                case ColorEnum.Purple:
                    return new Color(1,0,1);
                case ColorEnum.Cyan:
                    return Color.cyan;
                default:
                    return Color.white;
            }
        }
    }
    public class Primitive{
        public Vector3[] points;
        public float fValue;
        public DrawType type;
        public Color color;
        public Primitive(Element e){
            type=e.GetDrawType();
            if(type==DrawType.XValue||type==DrawType.YValue)
                fValue=float.Parse(e.GetText());
            else
                points=PointVisualizer.String2List(e.GetText());
            color=e.GetColor();
        }
    }
    public enum DrawType{
        Lines,
        LinesStripe,
        Point,
        Bounds,
        XValue,
        YValue
    }
}