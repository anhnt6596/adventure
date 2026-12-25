// Records every troop, both sides', for Docs/ui-mockups/troops.html: the game's own C# builds and moves them (Record.cs).
// After changing a troop's code or its card's numbers: node Tools/Mockup/troops/build.mjs
// Every recording is then checked (check.mjs). owed.json holds how many faults the troops made before the check still have:
// more of a kind than that and this ends in an error; fewer, and the smaller number is kept.
import {existsSync,readFileSync,readdirSync,writeFileSync,mkdirSync} from 'node:fs';
import {execFileSync} from 'node:child_process';
import {dirname,join} from 'node:path';
import {fileURLToPath} from 'node:url';
import {tmpdir} from 'node:os';
import {faults,load} from './check.mjs';
const here=dirname(fileURLToPath(import.meta.url)),root=join(here,'../../..'),temp=join(tmpdir(),'troops-build');
mkdirSync(temp,{recursive:true});
// The fisher is moved by the ship: only that part of it is taken.
const ship=readFileSync(join(root,'Assets/_Project/Script/CardBattle/Figures/DogShip.cs'),'utf8').replace(/\r/g,'').replace(/^﻿/,'');
const cut=(from,to)=>{
 const a=ship.indexOf(from),b=ship.indexOf(to,a+from.length);
 if(a<0||b<0)throw Error('DogShip.cs has changed, not found: '+(a<0?from:to));
 return ship.slice(a,b);
};
const member=head=>cut(head,'\n    }\n')+'\n    }\n';
const sliced=`using System.Collections.Generic;
using UnityEngine;
public class Fisher { }
public class FisherShip : MonoBehaviour
{
    ${cut('const float RodSnap','    // The crew\'s run indoors')}
    const float Deck = 0.02f;
    ${cut('public const float WaterY','\n')}
    static readonly Color FishingLine${cut('static readonly Color FishingLine','\n').slice('static readonly Color FishingLine'.length)}
    ${cut('const int FishSlots','\n')}
    ${cut('const float FisherBob','\n')}
    ${member('sealed class FishSlot')}
    readonly List<FishSlot> _fishSlots = new List<FishSlot>();
    ${member('sealed class Ring')}
    readonly List<Ring> _ripples = new List<Ring>();
    ${cut('const int RippleBits','\n')}
    ${cut('static readonly Color Foam','\n')}
    readonly List<BlockFigure> _dogs = new List<BlockFigure>();
    Transform _root, _spot;
    const float _width = 3.6f;

    // His slot's floor at height 0, facing +z.
    public static FisherShip Create(Transform parent)
    {
        var ship = new GameObject("Ship").AddComponent<FisherShip>();
        ship.transform.SetParent(parent, false);
        ship._root = ship.transform;
        ship._root.localScale = Vector3.one * _width;
        ship._root.localPosition = Vector3.down * Deck * _width;
        ship._root.localRotation = Quaternion.Euler(0f, 90f, 0f);
        ship._spot = ship.Pivot("Fish0", ship._root, Vector3.up * Deck);
        ship.Angler();
        ship._fishSlots[0].On = true;
        return ship;
    }
    const float Waterline = WaterY;
    public static float Water => (WaterY - Deck) * _width;
    public static float CatchLength => CatchTime + LineLag;
    public BlockFigure Figure => _fishSlots[0].Fisher;
    public void Catch() { _fishSlots[0].Catch = 0f; _fishSlots[0].FishFlying = false; }
    Transform Part(string name) => name == "Fish0" ? _spot : null;
    void Update() { Fishing(Time.deltaTime, Time.time); Ripples(Time.deltaTime); }
    ${member('BlockFigure Dog(Transform spot, Vector3 facing, float height, System.Func')}
    ${member('BlockFigure Dog(Vector3 spot')}
    ${member('void Angler()')}
    ${member('void Fishing(float dt')}
    ${cut('void Fishing(FishSlot s','    // A ring on the water at')}
    ${member('void Ripple(')}
    ${member('void Splash(')}
    ${member('void Ripples(')}
    ${member('static float Span(')}
    ${member('Transform Line(')}
    ${member('static void Lay(')}
    ${cut('static Vector3 V(','\n')}
    ${member('static Transform Find(')}
    ${member('Transform Pivot(')}
}
`;
writeFileSync(join(temp,'Fisher.cs'),sliced);
const out=join(root,'Docs/ui-mockups/troops');
mkdirSync(out,{recursive:true});
const run=(name,extra,only)=>{
 const bin=join(temp,name);
 execFileSync('dotnet',['build',join(here,'Troops.csproj'),'-c','Release','-v','q','-nologo',
  `-p:Sliced=${join(temp,'Fisher.cs')}`,`-p:BaseIntermediateOutputPath=${bin}/obj/`,`-p:OutputPath=${bin}/bin/`,...extra],{stdio:'inherit'});
 execFileSync('dotnet',[join(bin,'bin/Troops.dll'),join(root,'Assets/_Project/Configs/CardBattle/CardBattleConfig.asset'),out,...only],{stdio:'inherit'});
};
const troops=()=>readdirSync(out).filter(f=>f.endsWith('.js')&&!f.endsWith('.trial.js')&&!['index.js','atlas.js','trials.js'].includes(f)).map(f=>f.slice(0,-3));
const shape=id=>JSON.stringify(load(id).nodes),before=new Map(troops().map(id=>[id,shape(id)]));
run('game',[],[]);
// A look on trial: trial/ holds changed copies of the figures' files, recorded beside the game's own for the troops
// named here. Once approved the copies go over the game's files and trial/ goes.
const trials=[];
if(trials.length)run('trial',[`-p:Tried=${join(here,'trial')}/`],trials);
writeFileSync(join(out,'trials.js'),`window.TROOP_TRIALS=${JSON.stringify(trials)};\n`);
// The fisher's crate and bucket are painted; a page opened from disk may only use a picture it carries itself.
const picture=readFileSync(join(root,'Assets/_Project/Art/Textures/PropsAtlas.png')).toString('base64');
const cells=new Function('return '+readFileSync(join(root,'Docs/ui-mockups/ship-model.js'),'utf8').match(/const AtlasCells = (\{[\s\S]*?\});/)[1])();
writeFileSync(join(out,'atlas.js'),`window.TROOP_ATLAS='data:image/png;base64,${picture}';\nwindow.TROOP_ATLAS_CELLS=${JSON.stringify(cells)};\n`);

const owedAt=join(here,'owed.json'),first=!existsSync(owedAt),owed=first?{}:JSON.parse(readFileSync(owedAt,'utf8')),left={};
let bad=0;
for(const id of troops()){
 const all=faults(id),count={};
 for(const f of all)count[f.kind]=(count[f.kind]??0)+1;
 const over=first?[]:Object.keys(count).filter(k=>count[k]>(owed[id]?.[k]??0));
 if(over.length)bad++;
 for(const k in count)if(first||owed[id]?.[k])(left[id]??={})[k]=first?count[k]:Math.min(count[k],owed[id][k]);
 // An older troop that is being worked on has its old faults told too, to be put right while at it.
 const told=all.filter(f=>over.includes(f.kind)||before.get(id)!==shape(id));
 if(told.length)console.log(`${over.length?'FAULTY':'old faults'} ${id}\n`+told.map(f=>'  '+f.text).join('\n'));
}
writeFileSync(owedAt,'{\n'+Object.entries(left).map(([id,v])=>`  "${id}": ${JSON.stringify(v)}`).join(',\n')+'\n}\n');
if(bad){console.error(`${bad} troop(s) faulty: put them right, or give a flat part that must be a box its reason in flat.json.`);process.exitCode=1}
