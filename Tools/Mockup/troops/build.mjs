// Records every troop, both sides', for Docs/ui-mockups/troops.html: the game's own C# builds and moves them (Record.cs).
// After changing a troop's code or its card's numbers: node Tools/Mockup/troops/build.mjs
import {existsSync,readFileSync,writeFileSync,mkdirSync} from 'node:fs';
import {execFileSync} from 'node:child_process';
import {dirname,join} from 'node:path';
import {fileURLToPath} from 'node:url';
import {tmpdir} from 'node:os';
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
run('game',[],[]);
// A look on trial: trial/ holds changed copies of the figures' files, recorded beside the game's own for the troops
// named here. Once approved the copies go over the game's files and trial/ goes.
const trials=existsSync(join(here,'trial'))?['StickCat','ArmoredCat']:[];
if(trials.length)run('trial',[`-p:Tried=${join(here,'trial')}/`],trials);
writeFileSync(join(out,'trials.js'),`window.TROOP_TRIALS=${JSON.stringify(trials)};\n`);
// The fisher's crate and bucket are painted; a page opened from disk may only use a picture it carries itself.
const picture=readFileSync(join(root,'Assets/_Project/Art/Textures/PropsAtlas.png')).toString('base64');
writeFileSync(join(out,'atlas.js'),`window.TROOP_ATLAS='data:image/png;base64,${picture}';\n`);
