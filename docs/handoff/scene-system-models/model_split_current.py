"""2x2 の右上: 撤去の担い手の構成（通常の撤去・取消の掃除・回収・祖先の引き取り）は今のまま、
「実体の寿命」だけを論理の寿命から分けた規則。model_current.py の規則に次の 3 つの差だけを当てる。
 1. 締切が無い（Unity のロードの待ちは論理の側からいつでもやめられる。残ったロードの後始末は実体の置き場が持つ）
 2. Ready の前の Remove / 取り下げは保留しない。ロード中なら取消の掃除、Active なら通常の撤去をその場で始める
 3. NecessaryAlways の子への直接の Remove を親の Ready まで遅らせる規則は契約なので残す"""
import model_current as M
from model_current import *
_plan=M.plan
def op_remove(s,x):
    if ended(s,x) or s['anc'+x] or s['claim'+x] or s[x] in UNL or s['rar'+x] or s['rm'+x]: return
    if s[x]=='none': s[x]='end'; return
    if x=='C' and not s['hrC']:
        if s['canc']: return
        if s['C'] in LOADING: s['canc']=True; M.plan(s,'C'); s['cln']=s['cln'] or 'wait'
        else: start_remove(s,'C')
        return
    if not s['hr'+x]: s['rm'+x]=True; M.plan(s,x); return
    M.plan(s,x)
    if x=='N' and not s['hrC'] and not ended(s,'C'): s['rarN']=True; s['defer']=True; return
    start_remove(s,x)
def succ(t,V):
    out=[]; d=th(t)
    for lbl,u in M.succ(t,V):
        s=th(u)
        if DEFER:
            out.append((lbl,fz(s))); continue
        if lbl=='Withdraw':
            s=th(t); s['opW']=0
            if not(s['ancC'] or s['rmC'] or s['canc'] or s['claimC']):
                if s['C'] in LOADING: s['canc']=True; M.plan(s,'C'); s['cln']=s['cln'] or 'wait'
                else: start_remove(s,'C')
        if lbl.startswith('Remove('):
            x=lbl[7]; s=th(t); s['op'+x]=0; op_remove(s,x)
        if lbl=='n_pre ok' and s['gen']!='stop': s['dead']=False     # 締切を立てない
        out.append((lbl,fz(s)))
    if CANCEL and d['canc'] and d['gen'] in('c_load','n_load'):                 # 実体の待ちをやめる
        s=th(t); s['gen']='stop'; out.append(('lease wait canceled',fz(s)))
    return out
CANCEL=True   # 差 1: 実体の待ちをやめられる（実体の分離）。 False なら読込の完了まで掃除を始められない
DEFER=False   # 差 2 を当てない: Ready まで保留する
def run(V):
    s=S0(); s['recanc']=(); st=fz(s); par={st:None}; q=deque([st]); bad=[]
    while q:
        t=q.popleft(); n=succ(t,V); d=th(t)
        if not [x for x in n if not x[0].startswith(('Remove','Withdraw'))]:
            want=[x for x in 'PCN' if d[x] not in('ready','end','none')]
            fl=[r for r in 'PCN' if d['fl'+r] not in(None,'done')]
            left=[x for x in 'CN' if ended(d,'P') and not ended(d,x) and d[x]!='none']
            pend=[x for x in 'PCN' if (d['rm'+x] or d['rar'+x]) and not ended(d,x)]
            if want or fl or left or pend: bad.append((t,want,fl,left,pend))
        for l,u in n:
            if u not in par: par[u]=(t,l); q.append(u)
    return par,bad
def report(tag,V):
    if True:
        par,bad=run(V); per=set(); ow=set(); dead=0
        for t in par:
            d=th(t); dead+=d['dead'] or d['res']
            for x in 'CN': per.add(tuple(str(d[m+x]) if m=='claim' else d[m+x] for m in MARK)+((d['res'],d['dead'],d['canc']) if x=='C' else ('n',d['defer'])))
            ow.add(tuple(d['fl'+r] not in(None,'done') for r in 'PCN')+(d['rec'] not in(None,'done'),d['cln'] not in(None,'done')))
        print(f"回収の規則 v{V} + 実体の分離: states {len(par)} stuck {len(bad)} 印の組み合わせ {len(per)} 担い手の組み合わせ {len(ow)} 締切/予約のある状態 {dead}")
        for b in sorted(bad,key=lambda b:len(trace(par,b[0])))[:2]: print('   ',' -> '.join(trace(par,b[0])),'|',b[1:],{k:v for k,v in th(b[0]).items() if v not in(None,False,(),0)})
if __name__=='__main__':
    import sys
    me=sys.modules['__main__']
    for c,dfr,tag in((False,True,'今の規則'),(True,True,'差 1 だけ'),(False,False,'差 2 だけ'),(True,False,'差 1 と 2')):
        me.CANCEL=c; me.DEFER=dfr
        for V in(0,2): print('['+tag+']',end=' '); report(tag,V)
