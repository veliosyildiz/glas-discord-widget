// Zeigt im Rainmeter-Widget Glas\Discord den eigenen Sprachchannel. Liest nur mit, ueber Discords offizielle lokale Schnittstelle (RPC ueber IPC).
// Anmeldung per PKCE ohne geheimen Schluessel. Der Zugang liegt verschluesselt (Windows-Konto) in dc\zugang.bin.
using System;using System.Collections;using System.Collections.Concurrent;using System.Collections.Generic;using System.Diagnostics;using System.Drawing;using System.Drawing.Drawing2D;using System.Drawing.Imaging;using System.Drawing.Text;using System.IO;using System.IO.Pipes;using System.Linq;using System.Net;using System.Runtime.InteropServices;using System.Security.Cryptography;using System.Text;using System.Threading;using System.Web.Script.Serialization;
using J=System.Collections.Generic.Dictionary<string,object>;
class Dc{
 class P{public string id,name,avatar;public bool stumm,taub;}
 static string ort=AppDomain.CurrentDomain.BaseDirectory,dc,pipe="discord-ipc-",api="https://discord.com/api/v10",cdn="https://cdn.discordapp.com",skin=@"Glas\Discord";
 static readonly JavaScriptSerializer js=new JavaScriptSerializer();static readonly BlockingCollection<string> ein=new BlockingCollection<string>();
 static NamedPipeClientStream p;static Dictionary<string,P> leute=new Dictionary<string,P>();static HashSet<string> redet=new HashSet<string>();static List<string> plaetze=new List<string>();
 static string id,zugang,erneuern,kanal,kanalName="",server="",pruefer,altText="",altRede="",status="";static DateTime ablauf;static bool neu,rede,anmelden,erneuert;static HashSet<string> laedt=new HashSet<string>();
 static void Log(string t){try{var f=Path.Combine(ort,"discord-log.txt");if(File.Exists(f)&&new FileInfo(f).Length>60000)File.Delete(f);File.AppendAllText(f,DateTime.Now.ToString("dd.MM. HH:mm:ss")+" "+t+"\r\n");}catch{}}
 static string S(J o,string k){object v;return o!=null&&o.TryGetValue(k,out v)&&v!=null?v.ToString():null;}static J O(J o,string k){object v;return o!=null&&o.TryGetValue(k,out v)?v as J:null;}static bool B(J o,string k){object v;return o!=null&&o.TryGetValue(k,out v)&&v is bool&&(bool)v;}
 static string Rein(string s){var b=new StringBuilder();foreach(char c in s??""){if(c<' ')b.Append(' ');else{b.Append(c);if(c=='#'||c=='['||c=='%')b.Append('\u200B');}if(b.Length>60)break;}return b.ToString().Trim();}
 // --- Rainmeter anstossen
 [StructLayout(LayoutKind.Sequential)]struct CD{public IntPtr d;public int n;public IntPtr p;}[DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string k,string t);[DllImport("user32.dll")]static extern IntPtr SendMessageTimeout(IntPtr h,int m,IntPtr w,ref CD l,int f,int ms,out IntPtr r);
 static void Skins(string f){Bang("!CommandMeasure Logik \""+f+"\" \""+skin+"\"");if(skin==@"Glas\Discord")Bang("!CommandMeasure Logik \""+f+"\" \"Glas\\DiscordGross\"");}
 static void Bang(string s){var h=FindWindow("DummyRainWClass",null);if(h==IntPtr.Zero)return;var q=Marshal.StringToHGlobalUni(s);try{var c=new CD{d=(IntPtr)1,n=(s.Length+1)*2,p=q};IntPtr r;SendMessageTimeout(h,0x4A,IntPtr.Zero,ref c,2,500,out r);}finally{Marshal.FreeHGlobal(q);}}
 // --- Bilder: rund ausgeschnitten, ohne Bild die Anfangsbuchstaben auf lila Verlauf
 static void Rund(Action<Graphics,GraphicsPath> malen,string ziel){using(var b=new Bitmap(128,128,PixelFormat.Format32bppArgb)){using(var g=Graphics.FromImage(b))using(var w=new GraphicsPath()){g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;g.TextRenderingHint=TextRenderingHint.AntiAlias;w.AddEllipse(1,1,126,126);malen(g,w);}var t=ziel+".tmp";b.Save(t,ImageFormat.Png);if(File.Exists(ziel))File.Delete(ziel);File.Move(t,ziel);}}
 static string Buchstaben(string schl,string text){string z=Path.Combine(dc,"i_"+schl+".png");if(!File.Exists(z)){int h=0;foreach(char c in schl)h=(h*31+c)&0xffff;Color[] o={Color.FromArgb(200,170,255),Color.FromArgb(170,150,255),Color.FromArgb(225,165,245),Color.FromArgb(160,180,255)},u={Color.FromArgb(94,45,190),Color.FromArgb(70,45,170),Color.FromArgb(140,50,170),Color.FromArgb(60,60,170)};
   Rund((g,w)=>{using(var v=new LinearGradientBrush(new Rectangle(0,0,128,128),o[h%4],u[h%4],60f))g.FillPath(v,w);using(var f=new Font("Segoe UI",text.Length>2?34:44,FontStyle.Bold,GraphicsUnit.Pixel))using(var q=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})g.DrawString(text,f,Brushes.White,new RectangleF(0,2,128,128),q);},z);}return z;}
 static string Kuerzel(string n){var w=(n??"").Split(new[]{' ','_','.','-'},StringSplitOptions.RemoveEmptyEntries).Select(q=>q.FirstOrDefault(char.IsLetterOrDigit)).Where(c=>c!='\0').ToArray();return w.Length==0?"?":w.Length==1?char.ToUpper(w[0]).ToString():(""+char.ToUpper(w[0])+char.ToUpper(w[1]));}
 static bool Zahl(string s){return !string.IsNullOrEmpty(s)&&s.All(char.IsDigit);}static bool Hash(string s){return !string.IsNullOrEmpty(s)&&s.Length<80&&s.All(c=>char.IsLetterOrDigit(c)||c=='_');}
 static string Bild(P q){string k=Kuerzel(q.name);if(!Zahl(q.id))return Buchstaben("x",k);if(Hash(q.avatar)){string z=Path.Combine(dc,q.id+"_"+q.avatar+".png");if(File.Exists(z)){try{if((DateTime.Now-File.GetLastWriteTime(z)).TotalDays>1)File.SetLastWriteTime(z,DateTime.Now);}catch{}return z;}
   string sch=q.id+q.avatar,url=cdn+"/avatars/"+q.id+"/"+q.avatar+".png?size=128";bool los;lock(laedt)los=laedt.Add(sch);if(los)ThreadPool.QueueUserWorkItem(_=>{try{var r=(HttpWebRequest)WebRequest.Create(url);r.UserAgent="GlasWidget/1.0";r.Timeout=8000;using(var a=r.GetResponse())using(var s=a.GetResponseStream())using(var i=Image.FromStream(s))Rund((g,w)=>{using(var m=new Bitmap(128,128)){using(var h=Graphics.FromImage(m)){h.InterpolationMode=InterpolationMode.HighQualityBicubic;h.DrawImage(i,0,0,128,128);}using(var t=new TextureBrush(m))g.FillPath(t,w);}},z);ein.Add("bild");}catch(Exception x){Log("Bild: "+x.GetType().Name);}});}
  int hs=0;foreach(char c in k)hs=hs*131+c;return Buchstaben(q.id+"_"+hs,k);}
 // --- Ausgabe fuer das Widget
 static void Zeige(string st){status=st;var z=new StringBuilder(st+"\t"+Rein(kanalName)+"\t"+Rein(server)+"\t"+leute.Count);plaetze.Clear();if(st=="AN"){var l=leute.Values.OrderBy(q=>q.name,StringComparer.CurrentCultureIgnoreCase).ThenBy(q=>q.id).ToList();int n=l.Count>16?15:l.Count;
   for(int i=0;i<n;i++){plaetze.Add(l[i].id);z.Append("\n"+Rein(l[i].name)+"\t"+Bild(l[i])+"\t"+(l[i].taub?2:l[i].stumm?1:0)+"\t"+(redet.Contains(l[i].id)?1:0));}if(l.Count>16)z.Append("\nweitere\t"+Buchstaben("mehr"+(l.Count-15),"+"+(l.Count-15))+"\t0\t0");}
  neu=rede=false;string t=z.ToString();if(t==altText)return;altText=t;altRede=Rede();try{File.WriteAllText(Path.Combine(ort,"discord.txt"),t,new UTF8Encoding(false));Skins("Neu()");}catch{altText="";}}
 static string Rede(){return string.Concat(plaetze.Select(q=>redet.Contains(q)?"1":"0"));}
 static void ZeigeRede(){rede=false;string r=Rede();if(r==altRede)return;altRede=r;altText="";Skins("Reden('"+r+"')");}
 // --- Zugang
 static void Lade(){zugang=erneuern=null;try{var f=Path.Combine(dc,"zugang.bin");if(!File.Exists(f))return;var z=Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(f),null,DataProtectionScope.CurrentUser)).Split('\n');if(z[0]!=id)return;zugang=z[1];erneuern=z[2];ablauf=new DateTime(long.Parse(z[3]),DateTimeKind.Utc);}catch{Log("Zugang nicht lesbar");}}
 static void Sichere(){File.WriteAllBytes(Path.Combine(dc,"zugang.bin"),ProtectedData.Protect(Encoding.UTF8.GetBytes(id+"\n"+zugang+"\n"+erneuern+"\n"+ablauf.Ticks),null,DataProtectionScope.CurrentUser));}
 static void Vergiss(){zugang=erneuern=null;try{File.Delete(Path.Combine(dc,"zugang.bin"));}catch{}}
 // 1 = ok, 0 = abgelehnt, -1 = kein Netz
 static int Token(Dictionary<string,string> f){try{var r=(HttpWebRequest)WebRequest.Create(api+"/oauth2/token");r.Method="POST";r.UserAgent="GlasWidget/1.0";r.Timeout=10000;r.ContentType="application/x-www-form-urlencoded";f["client_id"]=id;var b=Encoding.UTF8.GetBytes(string.Join("&",f.Select(q=>q.Key+"="+Uri.EscapeDataString(q.Value))));using(var s=r.GetRequestStream())s.Write(b,0,b.Length);
   using(var a=r.GetResponse())using(var l=new StreamReader(a.GetResponseStream())){var o=js.Deserialize<J>(l.ReadToEnd());if(S(o,"access_token")==null)return 0;zugang=S(o,"access_token");erneuern=S(o,"refresh_token");ablauf=DateTime.UtcNow.AddSeconds(double.Parse(S(o,"expires_in")??"600000"));Sichere();return 1;}}
  catch(WebException x){var h=x.Response as HttpWebResponse;if(h==null){Log("Zugang: kein Netz");return -1;}string e="";try{using(var l=new StreamReader(h.GetResponseStream()))e=S(js.Deserialize<J>(l.ReadToEnd()),"error");}catch{}Log("Zugang abgelehnt: "+(int)h.StatusCode+" "+e);return (int)h.StatusCode>=500||(int)h.StatusCode==429?-1:0;}catch(Exception x){Log("Zugang: "+x.GetType().Name);return -1;}}
 static int Erneuere(){return string.IsNullOrEmpty(erneuern)?0:Token(new Dictionary<string,string>{{"grant_type","refresh_token"},{"refresh_token",erneuern}});}
 static string B64(byte[] b){return Convert.ToBase64String(b).TrimEnd('=').Replace('+','-').Replace('/','_');}
 // --- Verbindung zu Discord
 static void Sende(int op,object o){var b=Encoding.UTF8.GetBytes(js.Serialize(o));var k=new byte[8+b.Length];BitConverter.GetBytes(op).CopyTo(k,0);BitConverter.GetBytes(b.Length).CopyTo(k,4);b.CopyTo(k,8);p.Write(k,0,k.Length);p.Flush();}
 static void Cmd(string c,object a,string evt=null){var o=new J{{"cmd",c},{"nonce",Guid.NewGuid().ToString()},{"args",a??new J()}};if(evt!=null)o["evt"]=evt;Sende(1,o);}
 static bool Voll(Stream s,byte[] b){int n=0;while(n<b.Length){int r=s.Read(b,n,b.Length-n);if(r<=0)return false;n+=r;}return true;}
 static void Leser(object o){var s=(NamedPipeClientStream)o;try{var k=new byte[8];while(Voll(s,k)){int op=BitConverter.ToInt32(k,0),n=BitConverter.ToInt32(k,4);if(n<0||n>16000000)break;var b=new byte[n];if(!Voll(s,b))break;string t=Encoding.UTF8.GetString(b);if(op==1)ein.Add(t);else if(op==3)ein.Add("ping"+t);else if(op==2){Log("Discord hat getrennt: "+(t.Length>200?t.Substring(0,200):t));break;}}}catch{}ein.Add("ende");}
 static readonly string[] Evt={"VOICE_STATE_CREATE","VOICE_STATE_UPDATE","VOICE_STATE_DELETE","SPEAKING_START","SPEAKING_STOP"};
 static void Kanal(string k){if(k==kanal)return;if(kanal!=null)foreach(var e in Evt)Cmd("UNSUBSCRIBE",new J{{"channel_id",kanal}},e);leute.Clear();redet.Clear();kanal=k;kanalName=server="";if(k!=null)foreach(var e in Evt)Cmd("SUBSCRIBE",new J{{"channel_id",k}},e);}
 static P Mensch(J v){var u=O(v,"user");var s=O(v,"voice_state");string i=S(u,"id");if(i==null)return null;string n=S(v,"nick");if(string.IsNullOrEmpty(n))n=S(u,"global_name");if(string.IsNullOrEmpty(n))n=S(u,"username")??"?";bool t=B(s,"deaf")||B(s,"self_deaf");return new P{id=i,name=n,avatar=S(u,"avatar"),taub=t,stumm=t||B(s,"mute")||B(s,"self_mute")||B(s,"suppress")};}
 static bool Nachricht(string t){if(t=="ende")return false;if(t=="bild"){neu=true;return true;}if(t.StartsWith("ping")){Sende(4,js.DeserializeObject(t.Substring(4)));return true;}
  var o=js.Deserialize<J>(t);string cmd=S(o,"cmd"),evt=S(o,"evt");var d=O(o,"data");
  if(evt=="ERROR"){Log("Discord meldet bei "+cmd+": "+S(d,"code")+" "+S(d,"message"));if(cmd=="AUTHORIZE"){anmelden=false;return false;}if(cmd=="AUTHENTICATE"){if(erneuert){Vergiss();return false;}erneuert=true;int r=Erneuere();if(r==1)Cmd("AUTHENTICATE",new J{{"access_token",zugang}});else{if(r==0)Vergiss();return false;}}return true;}
  if(cmd=="DISPATCH"){switch(evt){
   case "READY":erneuert=false;if(zugang!=null)Cmd("AUTHENTICATE",new J{{"access_token",zugang}});else{var z=new byte[32];using(var r=RandomNumberGenerator.Create())r.GetBytes(z);pruefer=B64(z);string pr;using(var h=SHA256.Create())pr=B64(h.ComputeHash(Encoding.ASCII.GetBytes(pruefer)));Cmd("AUTHORIZE",new J{{"client_id",id},{"scope","rpc rpc.voice.read identify"},{"code_challenge",pr},{"code_challenge_method","S256"}});Zeige("WARTE");}break;
   case "VOICE_CHANNEL_SELECT":if(S(d,"channel_id")==null){Kanal(null);neu=true;}else Cmd("GET_SELECTED_VOICE_CHANNEL",null);break;
   case "VOICE_STATE_CREATE":case "VOICE_STATE_UPDATE":var m=Mensch(d);if(m!=null&&kanal!=null){leute[m.id]=m;neu=true;}break;
   case "VOICE_STATE_DELETE":var w=Mensch(d);if(w!=null){leute.Remove(w.id);redet.Remove(w.id);neu=true;}break;
   case "SPEAKING_START":if(S(d,"user_id")!=null&&redet.Add(S(d,"user_id")))rede=true;break;
   case "SPEAKING_STOP":if(S(d,"user_id")!=null&&redet.Remove(S(d,"user_id")))rede=true;break;}return true;}
  switch(cmd){
   case "AUTHORIZE":anmelden=false;var f=new Dictionary<string,string>{{"grant_type","authorization_code"},{"code",S(d,"code")??""},{"code_verifier",pruefer},{"redirect_uri","http://localhost"}};int e=Token(f);if(e==0){f.Remove("redirect_uri");e=Token(f);}if(e!=1)return false;Log("verbunden");Cmd("AUTHENTICATE",new J{{"access_token",zugang}});break;
   case "AUTHENTICATE":Cmd("SUBSCRIBE",null,"VOICE_CHANNEL_SELECT");Cmd("GET_SELECTED_VOICE_CHANNEL",null);break;
   case "GET_SELECTED_VOICE_CHANNEL":if(d==null){Kanal(null);neu=true;break;}string alt=kanal;Kanal(S(d,"id"));kanalName=S(d,"name");string g=S(d,"guild_id");if(string.IsNullOrEmpty(kanalName))kanalName="Anruf";if(g==null)server="Privat";else if(alt!=kanal||server=="")Cmd("GET_GUILD",new J{{"guild_id",g}});
    leute.Clear();object vs;if(d.TryGetValue("voice_states",out vs)&&vs is IEnumerable)foreach(var x in (IEnumerable)vs){var q=Mensch(x as J);if(q!=null)leute[q.id]=q;}redet.RemoveWhere(q=>!leute.ContainsKey(q));neu=true;break;
   case "GET_GUILD":if(kanal!=null){server=S(d,"name")??"";neu=true;}break;}
  return true;}
 static int ohne;static DateTime lebt=DateTime.Now;static bool Ende(){if((DateTime.Now-lebt).TotalSeconds<4)return ohne>3;lebt=DateTime.Now;ohne=Process.GetProcessesByName("Rainmeter").Length==0?ohne+1:0;return ohne>3;}
 static string Datei(string n){try{return File.ReadAllText(Path.Combine(ort,n)).Trim().Trim('\uFEFF');}catch{return null;}}
 static bool Gerufen(){var f=Path.Combine(ort,"discord-anmelden.txt");if(!File.Exists(f))return false;try{File.Delete(f);}catch{}return true;}
 static void Main(string[] a){bool frei;if(a.Length>4&&a[0]=="test"){pipe=a[1];api=cdn=a[2];skin=a[3];ort=a[4];}dc=Path.Combine(ort,"dc");
  using(var mx=new Mutex(true,"GlasDiscord"+(pipe=="discord-ipc-"?"":pipe),out frei)){if(!frei){try{if(!mx.WaitOne(8000))return;}catch(AbandonedMutexException){}}
   ServicePointManager.SecurityProtocol=(SecurityProtocolType)3072;Directory.CreateDirectory(dc);try{foreach(var f in Directory.GetFiles(dc,"*.png"))if((DateTime.Now-File.GetLastWriteTime(f)).TotalDays>14)File.Delete(f);}catch{}
   while(!Ende()){try{
     id=Datei("discord-id.txt");if(!Zahl(id)){Zeige("ID");Gerufen();Thread.Sleep(2000);continue;}
     if(zugang==null)Lade();if(Gerufen())anmelden=true;if(zugang==null&&!anmelden){Zeige("NEU");Thread.Sleep(700);continue;}
     p=null;for(int i=0;i<10&&p==null;i++){if(!File.Exists(@"\\.\pipe\"+pipe+i)&&i>0)continue;var v=new NamedPipeClientStream(".",pipe+i,PipeDirection.InOut,PipeOptions.Asynchronous);try{v.Connect(150);p=v;}catch{v.Dispose();}}
     if(p==null){kanal=null;leute.Clear();anmelden=false;Zeige("AUS");Thread.Sleep(4000);continue;}
     if(zugang!=null&&ablauf<DateTime.UtcNow.AddDays(1)&&Erneuere()==0){Vergiss();p.Dispose();continue;}
     string rest;while(ein.TryTake(out rest)){}kanal=null;leute.Clear();redet.Clear();new Thread(Leser){IsBackground=true}.Start(p);Sende(0,new J{{"v",1},{"client_id",id}});
     var abgleich=DateTime.Now;bool ok=true;while(ok&&!Ende()){string t;if(ein.TryTake(out t,1000)){ok=Nachricht(t);while(ok&&ein.TryTake(out t,neu?40:0))ok=Nachricht(t);}
      if(!ok)break;if(neu)Zeige(kanal==null?"FREI":"AN");else if(rede)ZeigeRede();if(status!="WARTE"&&(DateTime.Now-abgleich).TotalSeconds>90){abgleich=DateTime.Now;Cmd("GET_SELECTED_VOICE_CHANNEL",null);}}
    }catch(Exception x){Log(x.GetType().Name+" "+x.Message);}
    try{if(p!=null)p.Dispose();}catch{}kanal=null;leute.Clear();redet.Clear();if(zugang!=null)Zeige("AUS");Thread.Sleep(2500);}
   leute.Clear();Zeige("AUS");}}
}
