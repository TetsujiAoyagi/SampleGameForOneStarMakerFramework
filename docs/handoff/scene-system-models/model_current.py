"""現行の規則の抽象モデル。木は P(Ready 済み) - C(OnDemand) - N(C の NecessaryAlways)。
await と await の間を 1 遷移とし、全ての順序を幅優先で探索する。
写した規則: CompleteReady / RemoveInstance / PlanSubtreeClose / DrainAndRemoveAsync /
ReclaimFailedGroupAsync / CleanupCanceledGroupAsync / CleanupCanceledSceneCore(所有の無い Active の子を引き取る)。
写していない物: 同名の次の世代、旧い入口、IncrementalAlways、解放の失敗、閉鎖。"""
import sys
from collections import deque, Counter
KIDS={'P':['C'],'C':['N'],'N':[]}
SUB={'P':['C','N'],'C':['N'],'N':[]}
# ノードの段: none pre ploaded load loaded onl act ready / pu1 pu2 pu3 (3相) / lc1 lc2 (取消の掃除) / end
LOADING={'none','pre','ploaded','load','loaded','onl'}
ACTIVE={'act','ready'}
UNL={'pu1','pu2','pu3'}
def S0():
    s={}
    for x in 'PCN':
        s[x]='ready' if x=='P' else 'none'
        s['claim'+x]=None      # UnloadClaim
        s['anc'+x]=False       # ClosedByAncestor
        s['rm'+x]=False        # RemovalMarked
        s['rar'+x]=False       # RemoveAfterReady
        s['hr'+x]= x=='P'      # HasReachedReady
        s['fl'+x]=None         # 撤去の flow (root=x): None|drain|c1|c2|c3|term|o1|o2|o3|done
        s['co'+x]=()           # cohort
        s['clo'+x]=False       # SubtreeCloseStarted
    s['res']=False             # C の Reserved（需要 0、締切の後）
    s['dead']=False; s['canc']=False   # SceneGroup
    s['defer']=False           # DeferredMemberRemovals に N が居る
    s['gen']='c_pre'           # 生成の flow（C への要求の 1 本が C と N を進める）
    s['rec']=None              # 失敗の回収の flow: None|wait|n1|n2|n3|lc1|lc2|rm|done
    s['cln']=None              # 取消の掃除の flow: 同じ形
    s['fault']=1; s['C']='pre'
    s['opP']=s['opC']=s['opN']=s['opW']=1
    return s
def fz(s): return tuple(sorted(s.items(),key=lambda k:k[0]))
def th(t): return dict(t)
def ended(s,x): return s[x]=='end'
def closing(s,x): return s['anc'+x] or s['rm'+x] or s['rar'+x] or s['clo'+x] or s['claim'+x]
def plan(s,root):
    if s['clo'+root] or ended(s,root): return
    s['clo'+root]=True
    for x in SUB[root]:
        if ended(s,x): continue
        s['anc'+x]=True; s['clo'+x]=True
        if s[x]=='none' and x=='N':      # 未登録: その場で終わる
            s[x]='end'; continue
        if x=='C' and not s['dead'] and not s['canc'] and s['C'] in LOADING:
            s['canc']=True; s['cln']=s['cln'] or 'wait'
def start_remove(s,x):                  # RemoveScene(root=x)
    if s['claim'+x] or s['fl'+x]: return
    s['claim'+x]=x; plan(s,x); s['fl'+x]='drain'
def noload(s,root): return all(ended(s,y) or s[y] in ACTIVE|UNL for y in SUB[root] if s[y]!='none')
def allterm(s,root): return all(ended(s,y) or s[y]=='none' for y in SUB[root])
def held(s,x,anc,V):
    if s['claim'+x] or s[x] in UNL: return True
    if not anc: return False
    if V>=3 and not s['ancC'] and not s['claimC'] and s['C'] not in UNL: return False   # 印は C 自身の保留が付けた物（引き取る祖先は居ない）
    return True if V==0 else s[x] in ACTIVE
def reclaim(s):                          # 失敗した群 {C,N} の回収を始める
    if s['rec']: return
    s['recanc']=tuple(x for x in 'CN' if s['anc'+x])
    s['canc']=True; plan(s,'C'); s['rec']='wait'; s['gen']='stop'
def complete_ready(s,x):
    if s['claim'+x] or ended(s,x) or s[x] not in ACTIVE or s['anc'+x]: return
    s[x]='ready'; s['hr'+x]=True
    removal=s['rm'+x] or (x=='C' and s['res'])
    if removal: s['clo2']=0
    if removal or s['rar'+x]:
        if x=='N' and not s['hrC'] and not ended(s,'C'): s['defer']=True
        else: s['rar'+x]=False; s['rm'+x]=False; start_remove(s,x)
    if x=='C' and s['defer']:
        s['defer']=False
        if not ended(s,'N') and not s['claimN'] and not s['ancN']: s['rarN']=s['rmN']=False; start_remove(s,'N')
def op_remove(s,x):
    if ended(s,x) or s['anc'+x] or s['claim'+x] or s[x] in UNL or s['rar'+x] or s['rm'+x]: return
    if s[x]=='none': s[x]='end'; return
    if not s['hr'+x]:
        if x=='C' and not s['dead']:
            s['rmC']=True
            if not s['canc']: s['canc']=True; plan(s,'C'); s['cln']=s['cln'] or 'wait'
            return
        s['rm'+x]=True; plan(s,x); return
    plan(s,x)
    if x=='N' and not s['hrC'] and not ended(s,'C'): s['rarN']=True; s['defer']=True; return
    start_remove(s,x)
def succ(t,V):
    out=[]
    def add(lbl,f):
        s=th(t); s.pop('clo2',None); f(s); s.pop('clo2',None); out.append((lbl,fz(s)))
    s=th(t)
    # 環境の操作
    for x in 'PCN':
        if s['op'+x] and not (x=='N' and s['N']=='none'):
            def f(s,x=x): s['op'+x]=0; op_remove(s,x)
            add('Remove(%s)'%x,f)
    if s['opW'] and not s['hrC'] and not ended(s,'C'):
        def f(s):
            s['opW']=0
            if s['ancC'] or s['rmC'] or s['canc']: return
            if not s['dead']: s['canc']=True; plan(s,'C'); s['cln']=s['cln'] or 'wait'
            else: s['res']=True
        add('Withdraw',f)
    # 生成の flow
    g=s['gen']
    nxt={'c_pre':'n_pre','n_pre':'c_load','c_load':'n_load','n_load':'n_onl','n_onl':'n_stab','n_stab':'c_onl','c_onl':'c_stab','c_stab':'stop'}
    if g!='stop':
        node=g[0].upper(); other=s['rec'] or s['cln']
        def ok(s):
            # 待ちが明けた後の再確認
            cur=s['gen']; s['gen']=nxt[cur]
            if cur=='c_pre': s['C']='ploaded'
            if cur=='n_pre': s['N']='ploaded'
            if s['canc'] and not s['dead']: s['gen']='stop'; return
            if cur=='c_pre':
                if ended(s,'N'): s['gen']='stop'; return
                s['N']='pre'
            elif cur=='n_pre': s['dead']=True; s['C']='load'
            elif cur=='c_load': s['C']='loaded'; s['N']='load'
            elif cur=='n_load': s['N']='onl'
            elif cur=='n_onl': s['N']='act'
            elif cur=='n_stab': complete_ready(s,'N'); s['C']='onl'
            elif cur=='c_onl': s['C']='act'
            elif cur=='c_stab': complete_ready(s,'C')
        add(g+' ok',ok)
        if s['fault'] and g not in('c_load','n_load'):
            def bad(s):
                s['fault']=0
                if s['canc'] and not s['dead']: s['gen']='stop'; return
                if s['gen']=='c_stab' and (s['claimC'] or s['C'] not in ACTIVE): s['gen']='stop'; return
                reclaim(s)
            add(g+' throws',bad)
    # 撤去の flow
    for r in 'PCN':
        fl=s['fl'+r]
        if fl=='drain' and noload(s,r):
            def f(s,r=r):
                co=tuple(y for y in SUB[r] if s[y] in ACTIVE and not s['claim'+y])
                for y in co: s['claim'+y]=r; s[y]='pu1'
                s['co'+r]=co; s['fl'+r]='c1' if co else 'term'
            add('drain(%s) done'%r,f)
        elif fl in('c1','c2','c3'):
            def f(s,r=r,fl=fl):
                for y in s['co'+r]: s[y]={'c1':'pu2','c2':'pu3','c3':'end'}[fl]
                s['fl'+r]={'c1':'c2','c2':'c3','c3':'term'}[fl]
            add('cohort(%s) %s'%(r,fl),f)
        elif fl=='term' and allterm(s,r):
            def f(s,r=r): s[r]='pu1'; s['fl'+r]='o1'
            add('term(%s)'%r,f)
        elif fl in('o1','o2','o3'):
            def f(s,r=r,fl=fl): s[r]={'o1':'pu2','o2':'pu3','o3':'end'}[fl]; s['fl'+r]={'o1':'o2','o2':'o3','o3':'done'}[fl]
            add('own(%s) %s'%(r,fl),f)
    # 回収と取消の掃除（根 C の CleanupCanceledSceneCore を共有する）
    for k in('rec','cln'):
        v=s[k]
        if v=='wait':
            if k=='cln' and s['gen']!='stop': continue     # 進行中の PreLoad の決着を待つ
            if k=='rec':
                herE= not s['claimC'] and s['C'] not in UNL and s['C'] not in ACTIVE and not ended(s,'C')
                blocked=False
                for x in 'NC':
                    if ended(s,x) or s[x]=='none': continue
                    anc=x in s['recanc'] and not (V>=2 and herE)
                    if held(s,x,anc,V): blocked=True
                if blocked: continue
            def f(s,k=k):
                if ended(s,'C') or s['claimC'] or s['C'] in UNL: s[k]='done'; return
                if s['C'] in ACTIVE:
                    if k=='rec': start_remove(s,'C'); s[k]='done'
                    else: s[k]='done'
                    return
                if s['N'] in ACTIVE and not s['claimN']: s['claimN']='C'; s['N']='pu1'; s[k]='n1'
                elif s['N'] in UNL or s['claimN'] and not ended(s,'N'): s[k]='nw'
                elif s['N'] in LOADING and s['N']!='none': s['N']='lc1'; s[k]='nl'
                else: s['C']='lc1'; s[k]='lc1'
            add(k+' start',f)
        elif v in('n1','n2','n3'):
            def f(s,k=k,v=v):
                s['N']={'n1':'pu2','n2':'pu3','n3':'end'}[v]; s[k]={'n1':'n2','n2':'n3','n3':'lc1'}[v]
                if v=='n3': s['C']='lc1'
            add(k+' '+v,f)
        elif v=='nw' and ended(s,'N'):
            def f(s,k=k): s['C']='lc1'; s[k]='lc1'
            add(k+' N ended',f)
        elif v=='nl':
            def f(s,k=k): s['N']='end'; s['C']='lc1'; s[k]='lc1'
            add(k+' N cleaned',f)
        elif v=='lc1':
            def f(s,k=k): s['C']='end'; s[k]='done'
            add(k+' C cleaned',f)
    return out
MARK=['claim','anc','rm','rar','clo']
def run(V):
    s=S0(); s['recanc']=(); st=fz(s); par={st:None}; q=deque([st]); bad=[]
    while q:
        t=q.popleft(); n=succ(t,V); d=th(t)
        prog=[x for x in n if not x[0].startswith(('Remove','Withdraw'))]
        if not prog:
            want=[x for x in 'PCN' if d[x] not in('ready','end','none')]
            stuckflow=[r for r in 'PCN' if d['fl'+r] not in(None,'done')]
            leftover=[x for x in 'CN' if ended(d,'P') and not ended(d,x) and d[x]!='none']
            pend=[x for x in 'PCN' if (d['rm'+x] or d['rar'+x] ) and not ended(d,x)]
            if want or stuckflow or leftover or pend: bad.append((t,want,stuckflow,leftover,pend))
        for l,u in n:
            if u not in par: par[u]=(t,l); q.append(u)
    return par,bad
def trace(par,t):
    r=[]
    while par[t]: t,l=par[t]; r.append(l)
    return r[::-1]
if __name__=='__main__':
    for V,name in((0,'v0: SS-2 の B 初版（閉鎖の印だけを根拠に待つ）'),(1,'v1: 差し戻し 1 巡目の修正'),(2,'v2: 差し戻し 2 巡目の修正（今の code）'),(3,'v3: v2 + 「印を付けたのが根自身の保留なら待たない」')):
        par,bad=run(V)
        print(name,'states',len(par),'stuck',len(bad))
        if bad:
            b=min(bad,key=lambda b:len(trace(par,b[0])))
            print('   shortest:',' -> '.join(trace(par,b[0])),'| loading/teardown',b[1],'flows',b[2])
        coord=set(); per=set(); ow=set()
        for t in par:
            d=th(t)
            for x in 'CN':
                per.add(tuple(str(d[m+x]) if m=='claim' else d[m+x] for m in MARK)+((d['res'],d['dead'],d['canc']) if x=='C' else ('n',d['defer'])))
            ow.add(tuple(d['fl'+r] not in(None,'done') for r in 'PCN')+(d['rec'] not in(None,'done'),d['cln'] not in(None,'done')))
        print('   印の組み合わせ（C と N）',len(per),' 同時に走る撤去の担い手の組み合わせ',len(ow),' 最大同時数',max(sum(o) for o in ow))
