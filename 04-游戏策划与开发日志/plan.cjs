const fs=require('fs')
let html=`<!doctype html><meta charset="utf-8"><title>Make, Hide and Seek 游戏策划案与 Tripo API 申请说明</title>
<style>
@page{size:A4;margin:0}*{box-sizing:border-box}body{margin:0;color:#192d49;font:17px/1.75 "Noto Serif SC",SimSun; -webkit-print-color-adjust:exact}section{width:210mm;height:296mm;break-after:page;position:relative;padding:46px 57px}section:last-child{break-after:auto}header,footer{font:600 14px "Noto Sans SC",SimHei;display:flex;justify-content:space-between;color:#33557f;letter-spacing:1px;border-bottom:2px solid #2756b9;padding-bottom:12px}footer{position:absolute;bottom:37px;left:57px;right:57px;border:0;border-top:1px solid #b2c6e4;padding:12px 0 0;font-size:13px}h1{font-size:34px;line-height:1.3;margin:32px 0 16px;color:#132e59}h2{font-size:21px;margin:24px 0 8px;color:#174baf}p{margin:6px 0 14px}b{color:#1d4e9f}article{display:grid;grid-template-columns:144px 1fr;border-top:1px solid #c6d5ec;padding:12px 0}aside{background:#edf3ff;padding:16px 21px;margin:18px 0;border-left:4px solid #3165cf}svg{display:block;width:100%;margin:12px 0 17px;font:500 16px "Noto Sans SC",SimHei;fill:#15325f}small{font-size:14px;color:#52647f}em{font:600 17px "Noto Sans SC",SimHei;color:#2855ab;font-style:normal}.title{font:bold 49px Georgia;margin-bottom:5px;letter-spacing:-1.7px}strong{font-size:20px} section:first-of-type,section:nth-of-type(n+4){font-size:16px;line-height:1.61}section:nth-of-type(n+4) h2{margin-top:17px}section:nth-of-type(n+4) article{padding:9px 0}section:nth-of-type(n+4) svg{margin:9px 0 13px}section:first-of-type article{padding:10px 0}section:first-of-type aside{margin:12px 0}section:nth-of-type(3) aside{margin:12px 0}section:nth-of-type(2) article{padding:10px 0}</style>`
let n=0
function page(label,title,body){n++;html+='<section><header><span>TRIPOTHON S1.5　 CHAPTER ZERO</span><span>'+label+'</span></header>'+ (title?'<h1>'+title+'</h1>':'')+body+'<footer><span>Make, Hide and Seek　初版策划案　V0.2</span><span>Tripo API 申请说明　　 0'+n+'</span></footer></section>'}
const rows=a=>a.map(([a,b])=>'<article><b>'+a+'</b><div>'+b+'</div></article>').join('')
function chart(h,boxes,lines,labels=[]){
return '<svg viewBox="0 0 680 '+h+'"><defs><marker id="m'+n+'" markerWidth="7" markerHeight="7" refX="6" refY="3.5" orient="auto"><path fill="#4670b8" d="M0 0L7 3.5L0 7Z"/></marker></defs>'+lines.map(d=>'<path d="'+d+'" stroke="#4670b8" stroke-width="1.8" fill="none" marker-end="url(#m'+n+')"/>').join('')+boxes.map(([x,y,w,t,d])=>`<rect x="${x}" y="${y}" width="${w}" height="50" rx="5" fill="${d?'#2252ab':'#e9f1ff'}"/><text x="${x+w/2}" y="${y+31}" text-anchor="middle" fill="${d?'white':'#123268'}">${t}</text>`).join('')+labels.map(([x,y,t])=>`<text x="${x}" y="${y}" font-size="14" fill="#426191">${t}</text>`).join('')+'</svg>'}
const flow=(a,k=0)=>chart(56,a.map((t,i)=>[i*177,3,149,t,i===k]),[0,177,354].map(x=>'M'+(x+149)+' 28h25'))
page('项目概述','',`<h1 class="title">Make, Hide and Seek</h1><em>多人 3D 躲猫猫游戏策划案与 Tripo API 申请说明</em>
<p style="margin-top:24px">玩家在准备阶段根据地图环境描述想要的物件，由 Tripo 生成三维模型。躲藏者将物件放入场景，调整身体姿势藏入其中。寻找者可以移动、打开或破坏遮挡物，再用相机拍到露出的身体完成抓捕。</p>
<h2>单局流程</h2>
${chart(211,[[0,4,145,'考察地图'],[177,4,145,'生成物件',1],[354,4,145,'摆放与搭建'],[531,4,149,'调整姿势'],[531,101,149,'开始搜查',1],[354,101,145,'摄影判定'],[177,101,145,'回合结算'],[0,101,145,'兑换积分与道具']],['M145 29H174','M322 29H351','M499 29H528','M605 54V98','M531 126H502','M354 126H325','M177 126H148','M72 101V57','M552 101V76H425V57'],[[80,83,'下一局'],[295,188,'搜查期间可退出躲藏并使用背包内剩余物件']]).replace('M552 101V76H425V57','M605 151V187H664V57')}
<h2>Tripo 在游戏中的作用</h2>
${rows([['创造物件','同一张地图上，玩家可以根据环境改变物件的轮廓、比例与装饰。每局的新造型都会影响寻找者判断哪些物件值得检查。'],['参与物理交互','生成模型的形状为摆放占地、开门方向和可用空间提供依据。游戏用预设的物件类别和属性范围限制尺寸、质量与交互能力。'],['支持多人搜查','所有玩家从不同角度观察同一份模型。柜门能否遮住脚、缝隙里能否拍到人，取决于三维表面、角色姿势和相机位置。']])}
<aside><b>参赛原型</b>　拟使用 Unity 开发，面向喜欢多人派对和物理沙盒的玩家。首版计划用一张小地图完成一轮 3 至 5 分钟的试玩，拟报名休闲与模拟赛道。</aside>
<small>项目处于概念设计阶段。文中流程图与结构图用于说明拟实现的机制。</small>`)
page('模型生成','从玩家描述到可交互的三维物件',`
<p>开发团队预先编写物件原型、属性范围和交互组件。玩家决定要创造什么，Tripo 提供模型，大语言模型提出部件配置，Unity 校验并执行交互规则。</p>
<h2>生成与适配流程</h2>
${chart(300,[[0,4,192,'玩家描述物件'],[244,4,192,'Tripo 生成模型',1],[488,4,192,'拆分模型部件'],[488,108,192,'识别部件与用途'],[244,108,192,'校验结构与属性',1],[0,108,192,'存入玩家背包'],[244,229,192,'几何工具修正'],[488,229,192,'仅作遮挡或诱饵']],['M192 29H241','M436 29H485','M584 54V105','M488 133H439','M244 133H3 192'.replace('H3 192','H195'),'M296 158V226','M386 229V161','M436 254H485','M96 158V286H20V161'],[[201,122,'通过'],[219,194,'需修正'],[394,194,'复检'],[439,220,'修正失败'],[110,204,'部署时同步给全场玩家']]).replace('M96 158V286H20V161','M96 158V186').replace('<text x="110" y="204"','<text x="5" y="209"').replace('部署时同步给全场玩家','部署时同步模型')}
<h2>三类预设数据</h2>
${rows([['物件原型库','按结构分类。衣柜和冰箱可以共用立式柜体原型，行李箱和木箱共用箱体原型。水管、车辆等复杂结构留待后续扩展。'],['属性库','按类别限定外部尺寸、内部容积、质量、硬度、摩擦与通风性。材质影响破坏难度和舒适度，几何结构限制攀爬与容纳空间。'],['交互组件库','提供铰链、滑轨、抓取、拆卸等功能。大语言模型可选择已有组件并给出参数，程序拒绝越界配置和无法解除的锁定。']])}
<aside><b>失败处理</b>　若拆分后门板与柜体仍连成一体，系统会提示该物件不能藏人。对无法加载的结果，计划提供缓存模型并记录失败原因。</aside>`)
page('模型结构','以单门柜为例说明空间判定',`
<p>单门柜至少需要柜体、可以转动的门板和足以容纳角色的内部空间。生成模型提供外形，游戏端再建立可用内腔、简化碰撞体和门轴。</p>
<h2>柜门运动与身体占用范围</h2>
<svg viewBox="0 0 680 305"><rect width="680" height="305" fill="#f1f5fc"/>
${[0,1].map((v)=>`<g transform="translate(${v*330+56} 41)"><text x="100" y="-13" text-anchor="middle">${v?'姿势调整后':'姿势调整前'}</text><path fill="#d4e3ff" d="M0 0H190V100H0Z"/><path d="M0 100V0H190V100" fill="none" stroke="#193e78" stroke-width="10"/><path d="M190 100A190 190 0 0 1 134 234" stroke="#6080bd" stroke-dasharray="5 5" fill="none"/><path d="M0 100L134 234" stroke="#94addb" stroke-dasharray="5 5"/><rect x="39" y="22" width="110" height="52" rx="26" fill="#849fcf"/><rect x="${v?95:118}" y="${v?47:55}" rx="14" width="30" height="${v?42:72}" fill="${v?'#416ac0':'#bf4755'}"/><path d="M0 100L${v?'190 100':'184 147'}" stroke="#285bd5" stroke-width="7"/><circle cx="0" cy="100" r="8" fill="#122b55"/><text x="-24" y="128" font-size="14">门轴</text><text x="108" y="173" font-size="14">${v?'门板闭合':'腿部阻挡门板'}</text></g>`).join('')}</svg>
<small>俯视示意图　深蓝线表示门板，虚线表示开门轨迹，红色表示伸出柜体的腿部。</small>
<h2>从摆放到完成躲藏</h2>${flow(['检查距离与朝向','释放并等待稳定','拖动四肢摆姿势','加入重量复检'],2)}
<p>物件必须在允许的距离内摆放，不能穿墙或直接吸附到天花板。确认后启用重力和碰撞，斜放的物件可能滑落。结构稳定后，玩家才能开始调整姿势。</p>
<p>调整期间采用局部姿势预览。确认后重新计算组合重心和支撑负载。若结构倾倒，玩家需要重新安置。若只有腿部挡住柜门，可以继续调整，也可以接受暴露风险。</p>
<aside><b>验证重点</b>　从多个角度对照门板轮廓、碰撞体和相机视线，检查是否出现看似关得上却被空气挡住，或身体穿过门板的情况。</aside>`)
page('搜查与结算','寻找阶段的行动与抓捕规则',`
<p>搜查开始后停止 AI 生成。背包中未部署的物件仍可使用。物件一经确认摆放，双方都无法将其收回背包，寻找者必须实际检查物件内部。</p>
<h2>躲藏者转移流程</h2>
${flow(['退出藏身处','恢复自由行动','移动或部署物件','重新摆姿势'],1)}
<p>躲藏者必须先离开容器才能改变外部环境。其他玩家仍可搬运有人藏身的物件。能否搬动取决于重量、尺寸、抓取点和支撑条件。</p>
<p>例如，冰箱过重时，玩家可以把木板架在低处的推车旁，再合力把冰箱推上去。程序分别模拟推力、摩擦和承重，玩家自行决定如何组合。绳索牵引作为后续扩展。</p>
<h2>寻找者摄影判定</h2>
${chart(156,[[0,4,185,'举起相机拍摄'],[240,4,200,'检测取景范围'],[495,4,185,'检测人体遮挡',1],[495,99,185,'判定捕获'],[0,99,185,'调整角度或移开遮挡']],['M185 29H237','M440 29H492','M588 54V96','M525 54V76H92V96','M33 99V57'],[[224,70,'人体不可见或可见面积不足'],[596,80,'满足条件']])}
<p>使用射线检测人体可见区域，避免隔墙抓捕。露出的手脚也可以成为目标，最小可见面积由试玩确定。对封闭或堆叠结构，至少保留一条能通过开门、移动或拆除来获得拍摄角度的路径。</p>
<h2>信息与收益</h2>
${rows([['空间语音','即使躲藏者使用全局视角，声音也从角色所在位置发出。大声交流可能暴露藏身处。近距离切换视角的范围留待测试。'],['共享奖金池','躲藏者按存活时间获得奖励，寻找者按捕获人数获得奖励。寻找者在附近停留越久，躲藏者累积的额外收益越高。'],['奖励用途','游戏币可兑换创作积分，也能购买声响诱饵或侦察无人机。游戏内积分与 Tripo API 账户额度分别核算。']])}`)
page('额度申请','Tripo API 额度用途与验证计划',`
<p>申请赛事创作额度，用于测试准备阶段的三维模型生成、部件拆分、必要重试和多人同步。首轮优先评估两项指标，即生成物件能否按时投入对局，以及其中有多少能实际用于躲藏。</p>
<h2>首轮样本设计</h2>
<aside><strong>2 类容器 × 5 组描述 × 3 次重复 ＝ 30 次基础生成</strong><br>分别测试立式柜体和翻盖箱体。每类设置一组基础描述，另外四组分别改变尺寸比例、材质、门盖样式和表面装饰。重复相同描述以比较结果的稳定性。</aside>
<h2>从生成任务到实机验证</h2>
${flow(['记录任务编号','检查部件结构','验证交互与拍摄','统计用量和耗时'],2)}
${rows([['生成耗时','记录生成、拆分、下载和同步各环节的耗时，统计从提交到所有玩家可见的中位数和最长耗时，据此安排准备阶段的长度。'],['交互通过率','检查能否进入、合门、重新开启和拍摄。分别统计直接通过、修正后通过、降级使用与失败的数量。'],['多人一致性','让不同客户端从相同位置对照门缝和身体暴露范围。移动或推倒容器后复查，记录误拍、漏拍和无法接近的情况。'],['实际额度消耗','汇总基础生成、拆分和重试的实际扣费。以总消耗除以可用容器数量，估计每件可用物件的成本和后续试玩所需额度。']])}
<h2>使用记录与交付材料</h2>
<p>计划保留脱敏任务编号、输入描述、生成模型、部件对照图、修正记录与实机操作片段。按任务编号关联每个模型与游戏内的最终用途，作为 Tripo 使用证明和开发日志素材。</p>
<small>30 次为首轮基础生成计划，未包含拆分和重试。赛事积分能否用于 API 及具体扣费方式待确认，本文未将赛事积分折算为调用次数。</small>`)
fs.writeFileSync(require('path').join(__dirname,'plan.html'),html.replace('M605 151V187H664V57','M552 101V76H425V57').replace('M96 158V186','M96 158V186').replace('M499 29H528','M499 29H528'))


