// 25 x 30 indexed pixels. The top row leaves space for the upbeat.
public static class NightShiftArt {
 public const int W=25,H=30,Frames=64;
 static readonly string[] Drawing={
  ".........................",
  ".........kkkkkkk.........",
  ".......kktttttttkk.......",
  "......ktthhhhhhhttk......",
  ".....kthhmmmmmmmhhtk.....",
  "....kthmmmssssssmmhtk....",
  "....khmmssssssssssmhk....",
  "...kthmsssmmmmmmmmsmtk...",
  "...khmssmmhhhhhthhmsmk...",
  "...khmsmhtttkkkkkthmsk...",
  "..kkhmskmkkkfffffkkhskk..",
  "..ktkkkksffffffffffkkstk.",
  ".kthttksffffffffffffkmtk.",
  ".khmmtksfffaaffffaafkstk.",
  ".kmssmksfffwwffffwwfkmtk.",
  ".kmpwmksfffaaffffaafkmtk.",
  ".kmssmkssffffffffffksmtk.",
  "..kmkkttssffffffffkthmk..",
  "..kkcmkhtssffffsskthmkk..",
  "..kmsccckmmkmmmmtthksmk..",
  "...kmkmkkhhkttthhhskmk...",
  "...kkkmmkkkkhhhssskthk...",
  "..kmtkktmmkkkkkkkmhtskk..",
  ".kthmkmkhtmmmmmmtthsmkmk.",
  "kthmkkcckhhhmttthhkksssmk",
  "khmkwcccwkshmmthskwcckssk",
  "kmkwcpcccwkshmthkwccccksk",
  "kskcpppcccwkshtkwcccccksk",
  "kkwccpccckcckhkwckccccwkk",
  "kwcccccckccwktkwcckccccwk"
 };
 const string Keys=".ksmthawcpfd";
 static readonly uint[] Colors={0,0x101329,0x272045,0x374271,0x377a97,0x65d5ce,0xffb14d,0xfff6cf,0x9fc0d2,0xff4863,0x17152e,0x863657};
 public static byte[] Frame(int n){
  byte[] pixels=new byte[W*H*4];
  int beat=n%16;
  int lift=n>=16&&n<34?1:0;
  for(int y=0;y<H;y++)for(int x=0;x<W;x++){
   int v=y<22?y+lift:y;
   char c=Drawing[v][x];
   if(v>=13&&v<=15&&x>=10&&x<=18){
    int dx=n>=42&&n<54?1:0;
    bool eye=(x>=11-dx&&x<=12-dx)||(x>=17-dx&&x<=18-dx);
    bool closed=n==29||n==30||n==57;
    c=!eye?'f':closed?(v==15?'a':'f'):v==14?'w':'a';
   }
   if(v==15&&(x==3||x==4))c=beat<2?(x==4?'w':'p'):beat==4?'p':'d';
   if(v==20&&(x==9||x==10))c=n%7<2?'w':n%7<5?'h':'t';
   if(v==8&&x>9&&x<17&&x==n-25)c='w';
   if(c=='.')continue;
   uint color=Colors[Keys.IndexOf(c)];
   int p=(y*W+x)*4;
   pixels[p]=(byte)(color>>16);pixels[p+1]=(byte)(color>>8);pixels[p+2]=(byte)color;pixels[p+3]=255;
  }
  return pixels;
 }
}
