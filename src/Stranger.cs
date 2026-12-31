using UnityEngine;
using UnityEngine.UI;
public static partial class Coach {
 static Sprite[] nightSprites;
 static Image stranger,portraitShade;
 static RawImage originalFace;
 static Sprite previousShade;
 static bool wasEnabled;
 static float connectedAt;
 static void PrepareNightSprites(){
  if(nightSprites!=null&&nightSprites[0]!=null)return;
  const int w=NightShiftArt.W,h=NightShiftArt.H;
  var sheet=new Texture2D(w*8,h*8,TextureFormat.RGBA32,false);
  sheet.name="BeatCoach.NightShift";sheet.filterMode=FilterMode.Point;sheet.wrapMode=TextureWrapMode.Clamp;
  var colors=new Color32[w*h*NightShiftArt.Frames];
  for(int n=0;n<NightShiftArt.Frames;n++){
   var frame=NightShiftArt.Frame(n);
   for(int j=0;j<w*h;j++){
    int p=j*4;
    colors[(n/8*h+h-1-j/w)*w*8+n%8*w+j%w]=new Color32(frame[p],frame[p+1],frame[p+2],frame[p+3]);
   }
  }
  sheet.SetPixels32(colors);sheet.Apply(false,true);
  nightSprites=new Sprite[NightShiftArt.Frames];
  for(int n=0;n<nightSprites.Length;n++)
   nightSprites[n]=Sprite.Create(sheet,new Rect(n%8*w,n/8*h,w,h),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
 }
 static void ConnectCaller(RDInk dialogue){
  PrepareNightSprites();
  originalFace=dialogue.customPortrait.GetComponent<RawImage>();
  wasEnabled=originalFace.enabled;
  portraitShade=dialogue.portraitShadow;
  previousShade=portraitShade.overrideSprite;
  var obj=new GameObject("BeatCoach.Stranger",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
  stranger=obj.GetComponent<Image>();stranger.raycastTarget=false;
  var rt=stranger.rectTransform;
  rt.SetParent(originalFace.transform,false);
  rt.anchorMin=rt.anchorMax=rt.pivot=Vector2.zero;
  rt.sizeDelta=new Vector2(50,60);rt.anchoredPosition=Vector2.zero;
  connectedAt=Time.unscaledTime;
  AnimateCaller();
 }
 static void AnimateCaller(){
  int frame=Mathf.FloorToInt((Time.unscaledTime-connectedAt)*16)%nightSprites.Length;
  originalFace.enabled=false;
  stranger.sprite=nightSprites[frame];
  if(portraitShade!=null)portraitShade.overrideSprite=stranger.sprite;
 }
 static void DisconnectCaller(){
  if(stranger!=null){stranger.gameObject.SetActive(false);Object.Destroy(stranger.gameObject);}
  if(originalFace!=null)originalFace.enabled=wasEnabled;
  if(portraitShade!=null)portraitShade.overrideSprite=previousShade==portraitShade.sprite?null:previousShade;
  stranger=portraitShade=null;originalFace=null;previousShade=null;
 }
}
