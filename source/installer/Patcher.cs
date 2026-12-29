using Mono.Cecil;using Mono.Cecil.Cil;using System;using System.Collections.Generic;using System.IO;using System.Linq;
public static class Patcher{public static int Rodar(string[] args){
string M=args[0],hookDll=args[1],outDir=args[2];
var r=new DefaultAssemblyResolver();r.AddSearchDirectory(M);r.AddSearchDirectory(args[3]);
AssemblyDefinition Rd(string n)=>AssemblyDefinition.ReadAssembly(M+"/"+n+".dll",new ReaderParameters{AssemblyResolver=r,InMemory=true});
var cake=Rd("CakeBashAssembly");var frog=Rd("HighTeaFrogAssembly");var rew=Rd("RewiredAssembly");
var hk=AssemblyDefinition.ReadAssembly(hookDll,new ReaderParameters{AssemblyResolver=r}).MainModule.GetType("CB10");
int falhas=0;void OK(string s)=>Console.WriteLine("ok   "+s);void BAD(string s){falhas++;Console.WriteLine("FALHA "+s);}
TypeDefinition T(AssemblyDefinition a,string n)=>a.MainModule.GetTypes().FirstOrDefault(t=>t.FullName==n)??throw new Exception("tipo "+n);
MethodDefinition Mt(AssemblyDefinition a,string t,string m,int np=-1){var l=T(a,t).Methods.Where(x=>x.Name==m&&x.HasBody&&(np<0||x.Parameters.Count==np)).ToList();if(l.Count!=1)throw new Exception($"{t}.{m}: {l.Count}");return l[0];}
MethodReference H(ModuleDefinition mod,string n,params string[] ps){var m=hk.Methods.Single(x=>x.Name==n&&x.IsPublic&&(ps.Length==0||x.Parameters.Select(p=>p.ParameterType.Name).SequenceEqual(ps)));return mod.ImportReference(m);}
void Ini(MethodDefinition m,params Instruction[] ins){var f=m.Body.Instructions[0];var il=m.Body.GetILProcessor();foreach(var i in ins)il.InsertBefore(f,i);}
void Fim(MethodDefinition m,Func<Instruction[]> mk){var il=m.Body.GetILProcessor();foreach(var ret in m.Body.Instructions.Where(i=>i.OpCode==OpCodes.Ret).ToList()){var ins=mk();
  // reaproveita o ret para manter os desvios apontando para o codigo novo
  ret.OpCode=ins[0].OpCode;ret.Operand=ins[0].Operand;Instruction p=ret;foreach(var i in ins.Skip(1).Append(il.Create(OpCodes.Ret))){il.InsertAfter(p,i);p=i;}}}
Instruction I(OpCode o,object x=null)=>x switch{null=>Instruction.Create(o),MethodReference q=>Instruction.Create(o,q),FieldReference q=>Instruction.Create(o,q),_=>throw new Exception()};
int Ldc(Instruction i)=>i.OpCode.Code switch{Code.Ldc_I4_3=>3,Code.Ldc_I4_4=>4,_=>-1};
void Troca(Instruction i,int v){i.OpCode=OpCodes.Ldc_I4_S;i.Operand=(sbyte)v;}
foreach(var a in new[]{cake,frog,rew})foreach(var t in a.MainModule.GetTypes())foreach(var m in t.Methods)if(m.HasBody)_=m.Body.Instructions.Count;
// abrir desvios curtos so nos metodos mexidos
var mexidos=new HashSet<MethodDefinition>();void Mx(MethodDefinition m){if(mexidos.Add(m)){foreach(var i in m.Body.Instructions){i.OpCode=i.OpCode.Code switch{Code.Br_S=>OpCodes.Br,Code.Brtrue_S=>OpCodes.Brtrue,Code.Brfalse_S=>OpCodes.Brfalse,Code.Beq_S=>OpCodes.Beq,Code.Bne_Un_S=>OpCodes.Bne_Un,Code.Bge_S=>OpCodes.Bge,Code.Bgt_S=>OpCodes.Bgt,Code.Ble_S=>OpCodes.Ble,Code.Blt_S=>OpCodes.Blt,Code.Bge_Un_S=>OpCodes.Bge_Un,Code.Bgt_Un_S=>OpCodes.Bgt_Un,Code.Ble_Un_S=>OpCodes.Ble_Un,Code.Blt_Un_S=>OpCodes.Blt_Un,Code.Leave_S=>OpCodes.Leave,_=>i.OpCode};}}}
var cm=cake.MainModule;var fm=frog.MainModule;
// 1. indices por jogador seguros
{int n=0;foreach(var t in cm.GetTypes().ToList())foreach(var m in t.Methods.Where(x=>x.HasBody).ToList()){var L=m.Body.Instructions;for(int i=1;i<L.Count;i++){
  if(!L[i].OpCode.Code.ToString().StartsWith("Ldelem"))continue;if(!(L[i-1].Operand is MemberReference q&&q.Name=="PlayerIndex"))continue;
  Mx(m);m.Body.InitLocals=true;var v=new VariableDefinition(cm.TypeSystem.Int32);var ar=new VariableDefinition(cm.TypeSystem.Int32);m.Body.Variables.Add(v);m.Body.Variables.Add(ar);
  var il=m.Body.GetILProcessor();var alvo=L[i];
  foreach(var x in new[]{il.Create(OpCodes.Stloc,v),il.Create(OpCodes.Dup),il.Create(OpCodes.Ldlen),il.Create(OpCodes.Conv_I4),il.Create(OpCodes.Stloc,ar),il.Create(OpCodes.Ldloc,v),il.Create(OpCodes.Ldloc,ar),il.Create(OpCodes.Call,H(cm,"Mod"))})il.InsertBefore(alvo,x);
  i+=8;n++;}}
 if(n<50)BAD("indices "+n);else OK("indices seguros: "+n);}
// 2. listas de 4 -> 10
void New(AssemblyDefinition a,string t,string m,string el,int espera){int n=0;foreach(var me in T(a,t).Methods.Where(x=>x.Name==m&&x.HasBody)){var L=me.Body.Instructions;for(int i=1;i<L.Count;i++)if(L[i].OpCode==OpCodes.Newarr&&((TypeReference)L[i].Operand).Name==el&&Ldc(L[i-1])==4){Mx(me);Troca(L[i-1],10);n++;}}
 if(n!=espera)BAD($"{t}.{m} {el}[4]: {n}/{espera}");else OK($"{t}.{m} {el}[] x{n}");}
New(cake,"DecoratingGameMode",".ctor","DecoratingCake",1);New(cake,"DecoratingGameMode","Init","Int32",1);New(cake,"GateauRoyaleGameMode","Init","Single",1);
New(cake,"TutorialGameMode/RuntimeTutorialStep",".ctor","Int32",1);New(cake,"JamJar",".ctor","Int32",1);New(cake,"SprinklerStateEvent",".ctor","Int32",1);
New(cake,"TastyGameServer/StateMachineStateAcknowledgementHandler",".ctor","Boolean",1);New(cake,"TournamentData",".ctor","List`1",2);New(cake,"TournamentData",".ctor","PlayerStats",1);
New(cake,"CollectionMenu","Initialise","List`1",1);New(cake,"CollectionMenu",".ctor","Boolean",1);New(cake,"LevelSelectMenu",".ctor","Boolean",1);
// 3. mensagens internas: todo 4 vira 10
foreach(var t in new[]{"HighTeaFrog.Networking.PartySlotRequest","HighTeaFrog.Networking.PartyInfoUpdate"}){int n=0;foreach(var m in T(cake,t).Methods.Where(x=>x.HasBody))foreach(var i in m.Body.Instructions)if(Ldc(i)==4){Mx(m);Troca(i,10);n++;}if(n<7)BAD(t+" "+n);else OK(t+" x"+n);}
// 4. servidor local (confere o contexto antes de trocar)
{var m=Mt(cake,"TastyGameServer","GetNextAvailablePlayerIndex");var c=m.Body.Instructions.Where(i=>Ldc(i)==4).ToList();if(c.Count!=1)BAD("GetNext "+c.Count);else{Mx(m);Troca(c[0],10);OK("GetNextAvailablePlayerIndex");}
 m=Mt(cake,"TastyGameServer","OnServerReceivePartySlotRequest");Mx(m);var L=m.Body.Instructions;int n=0;
 foreach(var i in L.ToList()){int k=L.IndexOf(i);if(Ldc(i)==4){var nx=L[k+1];
   bool sub=nx.OpCode==OpCodes.Ldarg_0&&L[k+2].Operand is FieldReference f&&f.Name=="m_PlayerInfo";bool cmp=nx.OpCode==OpCodes.Blt||nx.OpCode==OpCodes.Bge;
   if(sub||cmp){Troca(i,10);n++;}}
   else if(Ldc(i)==3&&(L[k+1].OpCode==OpCodes.Ble||L[k+1].OpCode==OpCodes.Bgt)){Troca(i,9);n++;}}
 if(n!=4)BAD("PartySlot "+n);else OK("OnServerReceivePartySlotRequest x4");
 m=Mt(cake,"TastyParty","OnClientPlayerStateUpdate");Mx(m);L=m.Body.Instructions;n=0;foreach(var i in L)if(Ldc(i)==4&&i.Next.OpCode==OpCodes.Bge&&i.Previous.OpCode.Code.ToString().StartsWith("Ldloc")){Troca(i,10);n++;}
 if(n!=1)BAD("TastyParty "+n);else OK("TastyParty.OnClientPlayerStateUpdate");}
// 5. botoes personalizados: do 5o em diante usa os do 4o
{var m=T(cake,"TastyCharacterSystem").Methods.Single(x=>x.Name=="UpdateControllerBindings"&&x.Parameters.Count==1);Mx(m);int n=0;foreach(var i in m.Body.Instructions)if(Ldc(i)==3&&i.Next.OpCode==OpCodes.Bne_Un&&i.Previous.Operand is MemberReference q&&q.Name=="get_id"){i.Next.OpCode=OpCodes.Blt;n++;}if(n!=1)BAD("bindings "+n);else OK("UpdateControllerBindings");}
// 6. recompensa do torneio: mais de 4 usa a tabela de 4
{var m=Mt(cake,"TastyTournamentSystem","GetRewardAmountForPlayer");Mx(m);var p=m.Body.Instructions.First(i=>i.Operand is MemberReference q&&q.Name=="get_Count");var il=m.Body.GetILProcessor();
 var a=il.Create(OpCodes.Ldc_I4_4);var mm=cm.ImportReference(hk.Methods.Single(x=>x.Name=="Ate4"));il.InsertAfter(p,il.Create(OpCodes.Call,mm));OK("GetRewardAmountForPlayer");}
// 7. chamadas
void Entra(MethodDefinition m,string h,params string[] ps){Mx(m);Ini(m,I(OpCodes.Ldarg_0),I(OpCodes.Call,H(m.Module,h,ps)));OK("entrada "+m.DeclaringType.Name+"."+m.Name+" -> "+h);}
Entra(Mt(cake,"TastyCharacterSystem","Init"),"Cores");
Entra(Mt(cake,"CharacterSelectMenu","Open"),"Menu");
Entra(Mt(cake,"CharacterSelectMapDataModule","Awake"),"Pratos");
Entra(Mt(cake,"VictoryMapDataModule","SetOtherPlayer"),"Perdedores");
Entra(Mt(cake,"TournamentModeDataModule","InitialiseDecorationPlates"),"Torneio");
foreach(var n in new[]{"GetFirstUnusedSpawnPoint","GetRandomSpawnPoint","GetSpawnPoint"})Entra(Mt(frog,"SpawnPointCollection",n),"Entradas");
Entra(Mt(rew,"Rewired.InputManager","DetectPlatform"),"Controles");
{var m=Mt(cake,"TastyPlayerInfo","SelectRandomCharacter");Mx(m);Ini(m,I(OpCodes.Ldarg_1),I(OpCodes.Ldarg_0),I(OpCodes.Call,H(cm,"SoLivres")),Instruction.Create(OpCodes.Starg,m.Parameters[0]));OK("SelectRandomCharacter");}
{var t=T(cake,"SelectedCharacterSlot");var m=t.Methods.Single(x=>x.Name=="AssignCharacter");Mx(m);var c=t.Fields.Single(f=>f.Name=="CharacterInstance");var p=t.Fields.Single(f=>f.Name=="LastPrefabUsed");
 Fim(m,()=>new[]{I(OpCodes.Ldarg_0),I(OpCodes.Ldfld,c),I(OpCodes.Ldarg_0),I(OpCodes.Ldfld,p),I(OpCodes.Call,H(cm,"Tamanho"))});OK("AssignCharacter");}
void Sai(string t,string me,string arg){var m=Mt(cake,t,me);Mx(m);Fim(m,()=>new[]{I(OpCodes.Ldarg_0),I(OpCodes.Call,H(cm,"Icone",arg))});OK("icone "+t+"."+me);}
{var t=T(cake,"InGamePlayerIcon");var fa=t.Fields.Single(f=>f.Name=="m_AttachedPlayer");foreach(var n in new[]{"SetPlayer","OnPlayerTypeChanged"}){var m=Mt(cake,"InGamePlayerIcon",n);Mx(m);Fim(m,()=>new[]{I(OpCodes.Ldarg_0),I(OpCodes.Ldarg_0),I(OpCodes.Ldfld,fa),I(OpCodes.Call,H(cm,"Icone","InGamePlayerIcon","TastyPlayerInfo"))});OK("icone InGamePlayerIcon."+n);}}
foreach(var t in new[]{"InGamePlayerScoreIconHUDElement","GenericPlayerScoreIconHUDElement"})foreach(var n in new[]{"Attach","OnPlayerTypeChanged"})Sai(t,n,t);
foreach(var t in cm.GetTypes().Where(x=>x.BaseType?.Name=="PlayerScoreIcon").Select(x=>x.FullName).ToList())Sai(t,"Attach","PlayerScoreIcon");
{var m=Mt(cake,"RankOnlyEndScreenPlayerScoreIcon","SetRank");Mx(m);Fim(m,()=>new[]{I(OpCodes.Ldarg_0),I(OpCodes.Ldarg_1),I(OpCodes.Call,H(cm,"Colocacao"))});OK("SetRank");}
// 8. animacao de vitoria com muitos empatados
{int n=0;foreach(var t in cm.GetTypes().Where(x=>x.FullName.StartsWith("EndMatchMenu")))foreach(var m in t.Methods.Where(x=>x.HasBody)){foreach(var s in m.Body.Instructions.Where(i=>i.OpCode==OpCodes.Ldstr&&(string)i.Operand=="OnWin").ToList()){var i=s;for(int k=0;k<8;k++){i=i.Next;if(i.Operand is MemberReference q&&q.Name=="get_Count"){Mx(m);m.Body.GetILProcessor().InsertAfter(i,Instruction.Create(OpCodes.Call,H(cm,"Ate3")));n++;break;}}}}if(n!=1)BAD("OnWin "+n);else OK("OnWin");}
Entra(Mt(cake,"TournamentVoteDisplay","OnEnable"),"Bandeiras");
Entra(Mt(cake,"Cutscene","PlayCutscene"),"Cena");
Entra(Mt(cake,"TournamentEndStatsGlobalDisplay","ShowPlayerStats"),"Final");
void Alinha(string t,string me,string h){var m=Mt(cake,t,me);Mx(m);Fim(m,()=>new[]{I(OpCodes.Ldarg_0),I(OpCodes.Call,H(cm,h))});OK(h+" "+t);}
Alinha("GenericScoreBarHUDElement","Attach","AlinharJogo");Alinha("GenericEndScreenScoreBar","Attach","AlinharFim");Alinha("RankOnlyEndScreenScoreBar","AttachWithRank","AlinharFim");Alinha("TimerEndScreenScoreBar","AttachWithRank","AlinharFim");
{var m=Mt(cake,"TastyTournamentSystem","GetRewardAmountForPlayer");Mx(m);var f0=m.Body.Instructions[0];var ld=I(OpCodes.Ldarg_1);var gc=(MethodReference)m.Body.Instructions.First(i=>i.Operand is MethodReference q&&q.Name=="get_Count").Operand;
 var br=Instruction.Create(OpCodes.Brfalse,f0);Ini(m,ld,I(OpCodes.Call,H(cm,"NossoPremio")),br,I(OpCodes.Ldarg_1),I(OpCodes.Ldarg_2),I(OpCodes.Call,H(cm,"Premio")),I(OpCodes.Ret));OK("premio");}
{var t=T(cake,"TournamentVoteDisplay");var fs=t.Fields.Single(f=>f.Name=="m_VoteScore");var fd=t.Fields.Single(f=>f.Name=="m_VoteScoreIsDirty");var m=t.Methods.Single(x=>x.Name=="get_VoteCount");Mx(m);
 var p=m.Body.Instructions.Single(i=>i.OpCode==OpCodes.Stfld&&((FieldReference)i.Operand).Name=="m_VoteScoreIsDirty");var il=m.Body.GetILProcessor();foreach(var i in new[]{Instruction.Create(OpCodes.Stfld,fs),I(OpCodes.Ldc_I4_0),I(OpCodes.Ldarg_0)})il.InsertAfter(p,i);
 var m2=Mt(cake,"TournamentVoteDisplay","Reset");Mx(m2);Ini(m2,I(OpCodes.Ldarg_0),I(OpCodes.Ldc_I4_1),Instruction.Create(OpCodes.Stfld,fd));OK("contagem de votos");}
{var m=Mt(cake,"TastyMatchSystem","InitialiseGameMode");Mx(m);int n=0;foreach(var i in m.Body.Instructions)if(i.Operand is MethodReference q&&q.Name=="GetType"&&q.Parameters.Count==3){i.OpCode=OpCodes.Call;i.Operand=H(cm,"Tipo");n++;}if(n!=2)BAD("Tipo "+n);else OK("Tipo x2");
 m=Mt(cake,"CheckGameModeNode","Execute");Mx(m);var u=m.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ldfld&&((FieldReference)i.Operand).Name=="UniqueID");m.Body.GetILProcessor().InsertAfter(u,I(OpCodes.Call,H(cm,"ModoBot")));OK("ModoBot");
 {var fv=Mt(cake,"FindTargetWaspNode","Execute");Mx(fv);var p0=fv.Body.Instructions[0];Ini(fv,I(OpCodes.Ldarg_0),I(OpCodes.Ldarg_1),I(OpCodes.Ldarg_2),I(OpCodes.Call,H(cm,"VespaAlvo")),Instruction.Create(OpCodes.Brfalse,p0),Instruction.Create(OpCodes.Ldc_I4,1),I(OpCodes.Ret));OK("VespaAlvo");}
 m=Mt(cake,"GameModeSpecificHUDElement","ShouldBeActive");Mx(m);u=m.Body.Instructions.Single(i=>i.OpCode==OpCodes.Ldfld&&((FieldReference)i.Operand).Name=="UniqueID");m.Body.GetILProcessor().InsertAfter(u,I(OpCodes.Call,H(cm,"ModoPlacar")));OK("ModoPlacar");
 Alinha("LevelSelectMenu","InitialiseData","Fileira");}
Alinha("TastyMatchSystem","InitialiseGameMode","TimesInicio");
{void Fora(string t,string me,string h){var m=Mt(cake,t,me);Mx(m);var f0=m.Body.Instructions[0];Ini(m,I(OpCodes.Ldarg_0),I(OpCodes.Call,H(cm,h)),Instruction.Create(OpCodes.Brfalse,f0),I(OpCodes.Ret));OK(h);}
 {var m=T(cake,"AttackLauncher").Methods.Single(x=>x.Name=="ExecuteAttack"&&x.Parameters[0].ParameterType.Name=="Attack");Mx(m);var f0=m.Body.Instructions[0];Ini(m,I(OpCodes.Ldarg_0),I(OpCodes.Ldarg_1),I(OpCodes.Ldarg_2),I(OpCodes.Ldarg_3),I(OpCodes.Call,H(cm,"Bicada")),Instruction.Create(OpCodes.Brfalse,f0),I(OpCodes.Ret));OK("Bicada");}
 Fora("TastyMatchSystem","StartMatch","TimesSegurar");Fora("InGameWinnerEffect","OnWinnerChange","TimesBrilho");}

Entra(Mt(cake,"EndMatchMenu","InitialiseResults"),"TimesSomar");
{var m=Mt(cake,"EndMatchMenu","InitialiseResults");Mx(m);var w=T(cake,"EndMatchMenu").Fields.Single(f=>f.Name=="m_Winners");Fim(m,()=>new[]{I(OpCodes.Ldarg_0),I(OpCodes.Ldarg_0),I(OpCodes.Ldfld,w),I(OpCodes.Call,H(cm,"TimesPodio"))});OK("podio");
 m=Mt(cake,"CharacterHittable","Hit",8);Mx(m);var f0=m.Body.Instructions[0];Ini(m,I(OpCodes.Ldarg_0),Instruction.Create(OpCodes.Ldarg,m.Parameters[7]),I(OpCodes.Call,H(cm,"Amigo")),Instruction.Create(OpCodes.Brfalse,f0),I(OpCodes.Ldc_I4_0),I(OpCodes.Ret));OK("fogo amigo");}
{var m=Mt(cake,"LevelSelectMenu","Open");Mx(m);var t=T(cake,"LevelSelectMenu");var a=t.Fields.Single(f=>f.Name=="m_MainGameInstances");var b=t.Fields.Single(f=>f.Name=="m_MiniGameInstances");Ini(m,I(OpCodes.Ldarg_0),I(OpCodes.Ldarg_0),I(OpCodes.Ldfld,a),I(OpCodes.Ldarg_0),I(OpCodes.Ldfld,b),I(OpCodes.Call,H(cm,"Faltantes")));OK("Faltantes");}
{var m=Mt(cake,"TastyPlayerInfo","SelectRandomCharacter");Mx(m);var f0=m.Body.Instructions[0];Ini(m,I(OpCodes.Ldarg_0),I(OpCodes.Call,H(cm,"Sortear")),Instruction.Create(OpCodes.Brfalse,f0),I(OpCodes.Ret));OK("Sortear");}
Entra(Mt(cake,"WeaponHolder","ImpactWeapon"),"Pancada");
Entra(Mt(cake,"TournamentData","InitialiseMapAndModeAvailability"),"Disponiveis");
Alinha("PlayerDataSystem","CheckForUnlockable","Liberar");
{var m=Mt(cake,"TournamentGameModeAndMapVoteState","GenerateVoteOptions");Mx(m);Fim(m,()=>new[]{I(OpCodes.Ldarg_1),I(OpCodes.Call,H(cm,"Chefao"))});OK("Chefao");
 void Pula(string me,string h){var x=Mt(cake,"TournamentGameModeAndMapVoteState",me);Mx(x);var f=x.Body.Instructions[0];Ini(x,I(OpCodes.Call,H(cm,h)),Instruction.Create(OpCodes.Brfalse,f),I(OpCodes.Ret));OK(h+" "+me);}
 Pula("DisplayPhaseTitle","TituloChefe");Pula("SetupTutorialText","SemVoto");Pula("EquipAllPlayersWithFlags","SemVoto");Pula("DisplayVoteResult","SemVoto");
 m=Mt(cake,"TournamentGameModeAndMapVoteState","DisplayVoteOptions");Mx(m);Fim(m,()=>new[]{I(OpCodes.Call,H(cm,"QuadroChefe"))});OK("QuadroChefe");
 Entra(Mt(cake,"TastyTournamentSystem","SetupTournamentBeforeTransition"),"RodadaExtra");Entra(Mt(cake,"TournamentProgressionTimeline","Display"),"Trilho");
 m=Mt(cake,"TournamentProgressionTimeline","Display");Fim(m,()=>new[]{I(OpCodes.Ldarg_0),I(OpCodes.Ldarg_2),I(OpCodes.Call,H(cm,"TrilhoTexto"))});OK("TrilhoTexto");}
Entra(Mt(cake,"DecoratingCake","PrepareToDecorate"),"BoloCai");Alinha("DecoratingCake","Update","BoloAnda");Alinha("DecoratingAimController","Start","Confeiteiro");
{var m=Mt(cake,"DecoratingIcingManagementNode","Execute");Mx(m);int n=0;var L=m.Body.Instructions;foreach(var i in L.ToList()){int k=L.IndexOf(i);if(Ldc(i)==4&&L[k+1].OpCode==OpCodes.Add){m.Body.GetILProcessor().InsertBefore(i,I(OpCodes.Call,H(cm,"Quarto")));n++;}}if(n!=1)BAD("Quarto "+n);else OK("Quarto");}
{var m=Mt(cake,"TastyTournamentSystem","SetSceneLocationFromIndex");Mx(m);Ini(m,I(OpCodes.Ldarg_1),I(OpCodes.Call,H(cm,"Canto")),Instruction.Create(OpCodes.Starg,m.Parameters[0]));OK("Canto");}
{var m=Mt(cake,"TastyTournamentSystem","StartNextPhaseAfterMatch");Mx(m);var f0=m.Body.Instructions[0];Ini(m,I(OpCodes.Ldarg_0),I(OpCodes.Call,H(cm,"Direto")),Instruction.Create(OpCodes.Brfalse,f0),I(OpCodes.Ret));OK("Direto");}
foreach(var x in new[]{"GetSprinklerPositionNode","IsInSprinklerAreaNode","IsSprinklerPositiveNode"}){var m=Mt(cake,x,"Execute");Mx(m);Ini(m,I(OpCodes.Ldarg_2),I(OpCodes.Call,H(cm,"Granulado")));OK("Granulado "+x);}
Entra(Mt(cake,"SkewerTargetSpawner","Initialise"),"Fondue");
{var m=Mt(cake,"TournamentResultState","OnResultCutsceneEvent");Mx(m);var f0=m.Body.Instructions[0];Ini(m,I(OpCodes.Ldarg_0),I(OpCodes.Ldarg_2),I(OpCodes.Call,H(cm,"FinalEvento")),Instruction.Create(OpCodes.Brtrue,f0),I(OpCodes.Ret));OK("FinalEvento");}
{var m=Mt(frog,"WwiseEventList","SendSoundEvent");Mx(m);var f0=m.Body.Instructions[0];Ini(m,I(OpCodes.Ldarg_0),I(OpCodes.Call,H(m.Module,"FinalSom")),Instruction.Create(OpCodes.Brtrue,f0),I(OpCodes.Ret));OK("FinalSom");}
{var m=Mt(cake,"PlayerResultPlate","AssignPlayer");Mx(m);Fim(m,()=>new[]{I(OpCodes.Ldarg_0),I(OpCodes.Ldarg_1),I(OpCodes.Call,H(cm,"FinalCor"))});OK("FinalCor");}
Entra(Mt(cake,"TournamentShoppingState","InitShop"),"Loja");
foreach(var (x,h) in new[]{("FindAvailableCaterpillarPlateNode","Prato")}){var m=Mt(cake,x,"Execute");Mx(m);Ini(m,I(OpCodes.Ldarg_2),I(OpCodes.Call,H(cm,h)));OK(h);}
{var m=Mt(cake,"ControllerAssignmentElement","Init");Mx(m);var fi=T(cake,"ControllerAssignmentElement").Fields.Single(f=>f.Name=="m_IndicesPerOption");int n=0;foreach(var i in m.Body.Instructions)if(Ldc(i)==4&&i.Next!=null&&i.Next.OpCode.Code is Code.Blt or Code.Bge or Code.Clt){Troca(i,10);n++;}
 var g=m.Body.Instructions.Single(i=>i.OpCode==OpCodes.Stfld&&((FieldReference)i.Operand).Name=="m_IndicesPerOption");var il=m.Body.GetILProcessor();foreach(var i in new[]{I(OpCodes.Stfld,fi),I(OpCodes.Call,H(cm,"Vagas")),I(OpCodes.Ldarg_0)})il.InsertAfter(g,i);
 Ini(m,I(OpCodes.Ldarg_0),I(OpCodes.Call,H(cm,"ControleAntes")));Fim(m,()=>new[]{I(OpCodes.Ldarg_0),I(OpCodes.Ldarg_0),I(OpCodes.Ldfld,fi),I(OpCodes.Call,H(cm,"ControleDepois"))});
 var m2=Mt(cake,"ControllerAssignmentElement","OnChoiceUpdated");Mx(m2);int n2=0;foreach(var i in m2.Body.Instructions)if(Ldc(i)==4&&i.Next!=null&&(i.Next.OpCode.Code is Code.Blt or Code.Bge or Code.Clt)){Troca(i,10);n2++;}if(n!=1||n2!=1)BAD("controles "+n+" "+n2);else OK("controles");}
Entra(Mt(cake,"OptionsMenu/DeviceAssignmentSubMenu","Initialise"),"ControleLinhas");
{int n=0;string q0="";foreach(var t in cake.MainModule.GetTypes().ToList())foreach(var m in t.Methods.Where(x=>x.HasBody).ToList()){if(!m.Body.Instructions.Any(i=>i.Operand is MethodReference q&&q.Name=="Score"&&q.DeclaringType.Name=="ScoringFeedback"))continue;if(t.Name.StartsWith("EndMatchMenu")||t.Name=="ShopInteraction")continue;
 foreach(var i in m.Body.Instructions.Where(i=>i.Operand is MethodReference q&&q.Name=="get_PlayerColor").ToList()){Mx(m);i.OpCode=OpCodes.Call;i.Operand=H(cm,"CorPonto");n++;q0+=" "+t.Name;}}if(n<7)BAD("CorPonto "+n+q0);else OK("CorPonto x"+n+q0);}
{var m=Mt(cake,"TastyTournamentSystem","PlayTournamentLobbyMusicTrack");Mx(m);var f0=m.Body.Instructions[0];Ini(m,I(OpCodes.Ldarg_0),I(OpCodes.Ldarg_1),I(OpCodes.Call,H(cm,"SemMusica")),Instruction.Create(OpCodes.Brfalse,f0),I(OpCodes.Ret));OK("SemMusica");}
{var m=Mt(cake,"VoteFlag","AssignPlayer");Mx(m);Fim(m,()=>new[]{I(OpCodes.Ldarg_0),I(OpCodes.Ldarg_1),I(OpCodes.Call,H(cm,"CorVoto"))});OK("CorVoto");}
Console.WriteLine("falhas: "+falhas);if(falhas>0)return 1;
Directory.CreateDirectory(outDir);cake.Write(outDir+"/CakeBashAssembly.dll");frog.Write(outDir+"/HighTeaFrogAssembly.dll");rew.Write(outDir+"/RewiredAssembly.dll");File.Copy(hookDll,outDir+"/CakeBash10.dll",true);
return 0;
}}
