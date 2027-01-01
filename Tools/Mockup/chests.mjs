import {writeFileSync,existsSync,readFileSync,mkdtempSync} from 'node:fs'
import {randomUUID} from 'node:crypto'
import {tmpdir} from 'node:os'
import {join} from 'node:path'
import {execFileSync} from 'node:child_process'
import {pathToFileURL,fileURLToPath} from 'node:url'

// Keep the same registration for both pieces, including the empty space.
function art(kind){
 const gem=kind==='premium', gear=kind==='gear'
 const gradient=(id,colors)=>'<linearGradient id="'+id+'" x2="0" y2="1">'+colors.split(' ').map((c,i,a)=>'<stop offset="'+i/(a.length-1)+'" stop-color="#'+c+'"/>').join('')+'</linearGradient>'
 const defs=gradient('metal',gear?'fffcdc ffe8a2 e7ae52 ad5630':'fffac0 ffdb54 ffa519 c76119')+
 gradient('lid',gem?'d7b2ff 975bea 6134ab 44207a':gear?'b6ffbe 53db96 1a9b77 0b5357':'ffdc84 ff9540 e05521 972925')+
 gradient('wood',gem?'974df6 6624bb 351b79':gear?'45c68c 198569 104654':'f78634 c54a20 792036')+
 gradient('ice','ffffff 57ffff 00c2ff 3057ee')
 const p=(d,f='metal',s=3,c='#281732')=>'<path d="'+d+'" fill="'+(f.startsWith('#')?f:'url(#'+f+')')+'" stroke="'+c+'" stroke-width="'+s+'"/>'
 const both=a=>a+'<g transform="translate(240 0) scale(-1 1)">'+a+'</g>'
 const wrap=a=>'<svg xmlns="http://www.w3.org/2000/svg" width="768" height="768" viewBox="0 0 240 240"><defs>'+defs+'</defs><g stroke-linejoin="round" stroke-linecap="round">'+a+'</g></svg>'
 const stud=(x,y)=>'<circle cx="'+x+'" cy="'+y+'" r="4" fill="#532841"/><circle cx="'+x+'" cy="'+(y-1)+'" r="2.6" fill="#fff9ae"/>'
 const emblem=gear?
  p('M124 141L123 148L127 151L134 146Q137 157 125 158L115 168Q107 169 108 162L118 152Q115 144 124 141Z','#154642',1.5)
  :'<g fill="#592035"><path d="M109 160Q120 142 131 160Q134 168 120 165Q106 168 109 160"/>'+[[-14,151],[-5,145],[5,145],[14,151]].map(([x,y])=>'<ellipse cx="'+(120+x)+'" cy="'+y+'" rx="3.7" ry="4.6"/>').join('')+'</g>'
 const badge=gem?
  both(p('M52 133L98 145L107 172L73 163Z','metal',3)+p('M68 143L95 150L99 159Z','#fff6ab',0))+
  p('M83 146L97 130H143L157 146L120 182Z','metal',4)+
  p('M94 147L104 137H136L146 147L120 171Z','ice',3)+
  p('M97 148H143L120 169Z','#137edb',0)+p('M109 148L116 138H125L131 148L120 167Z','ice',0)+
  p('M98 146L105 139H114L109 146Z','#fff',0)
  :p('M98 134H142V157Q140 171 120 175Q100 171 98 157Z','metal',4)+emblem
 const base=
 p('M26 108H214L208 190L198 199H42L32 190Z','wood',6)+
 p('M30 119H210V135L30 130Z','#240e3688',0)+
 both(p('M34 155H89L68 159H34ZM34 172H80L52 175H34Z','#32112c88',0)+p('M61 139L81 141L61 143ZM63 163L88 165H63Z','#ffffff55',0))+
 p('M29 114H54L59 181H181L186 114H211L207 190L199 197H41L33 190Z','metal',4)+
 p('M39 185H199L193 188H46Z','#fff6a1',0)+both(stud(44,145)+stud(46,174))+
 p('M24 123L31 100H209L216 123Z','#ffe58a',4)+p('M35 117L39 106H201L205 117Z','#582341',0)+badge
 const cap=gem?
 p('M15 110V79Q15 64 33 55L66 39H174L207 55Q225 64 225 79V110Z','lid',6)+
 p('M24 75L67 44H173L216 75L169 59H71Z','#ffc9ff80',0)+
 both(p('M28 106V76Q28 64 41 56L71 39H93L65 66Q56 74 56 86V106Z','metal',4)+
 p('M35 89V77L44 65L71 46L45 75Z','#fffdb5',0)+stud(42,95)+
 p('M63 77L120 91V102L63 85Z','metal',2))+
 p('M101 67L120 47L139 67L120 93Z','metal',3)+p('M110 67L120 56L130 67L120 82Z','ice',2)
 :gear?
 p('M83 67V50L90 44H150L157 50V67H142V57H98V67Z','metal',5)+
 p('M20 108V82L42 61H198L220 82V108Z','lid',6)+
 p('M27 82L46 65H194L213 82Z','#c5ffbc88',0)+
 both(p('M34 107V82L54 61H79L59 82V107Z','metal',4)+p('M40 82L56 65H69L54 82Z','#fff8ce',0)+stud(47,94))
 :p('M20 110V91Q20 48 63 48H177Q220 48 220 91V110Z','lid',6)
 const lid=cap+(gear||gem?'':p('M35 75Q43 54 65 54H175Q193 55 202 68L69 65Z','#fff9c477',0)+
 p('M26 88H214L180 91H28Z','#280e4155',0)+
 both(p('M34 108Q30 58 63 48H85Q55 62 59 108Z','metal',4)+p('M40 98V84L48 72L44 85V98Z','#fffeb4',0)+stud(47,94)))+
 p(gem?'M13 103H227V121H13Z':'M19 103H221V121H19Z','metal',5)+p('M23 106H216L202 110H23Z','#fffdb3',0)+both(stud(32,114))+
 p('M99 101H141L136 113H104Z','metal',3)
 return {base:wrap(base),lid:wrap(lid)}
}
const files={}
for(const k of ['basic','premium','gear'])for(const [part,svg] of Object.entries(art(k))) files[k+'-'+part]=svg
const tmp=mkdtempSync(join(tmpdir(),'chests-')),page=join(tmp,'render.html')
writeFileSync(page,`<!doctype html><body><script>
(async()=>{let out={}
for(const [name,s] of Object.entries(${JSON.stringify(files)})){
 const img=new Image();img.src='data:image/svg+xml,'+encodeURIComponent(s);await img.decode()
 const c=document.createElement('canvas');c.width=c.height=768;c.getContext('2d').drawImage(img,0,0)
 out[name]=c.toDataURL()
}
document.body.textContent=JSON.stringify(out)})()</script>`)
const dom=execFileSync(process.env.CHROME||'C:/Program Files/Google/Chrome/Application/chrome.exe',['--headless=new','--user-data-dir='+join(tmp,'profile'),'--virtual-time-budget=5000','--dump-dom',pathToFileURL(page).href],{encoding:'utf8',timeout:30000,maxBuffer:1<<24})
const dir=fileURLToPath(new URL('../../Assets/_Project/UI/Icons/',import.meta.url))

for(const [key,data] of Object.entries(JSON.parse(dom.match(/<body>(.*)<\/body>/)[1]))){
 const file=join(dir,'chest-'+key+'.png')
 writeFileSync(file,Buffer.from(data.split(',')[1],'base64'))
 if(!existsSync(file+'.meta'))writeFileSync(file+'.meta',readFileSync(join(dir,'guide-arrow.png.meta'),'utf8').replace(/guid: \w+/,'guid: '+randomUUID().replaceAll('-','')))
}
