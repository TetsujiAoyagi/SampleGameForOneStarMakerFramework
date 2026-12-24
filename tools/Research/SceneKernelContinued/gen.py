"""書き換えた test（…_Continued）を、元の本体と差分の一覧（edits/*.py）から作る。

使い方: python gen.py            … 全部の <Class>.Continued.cs を書き、元の class へ partial を足す
差分の一覧が、替えた言明の一覧でもある。どの差分も、元の本体のちょうど 1 か所に当たらなければ止まる。
"""
import glob, hashlib, io, os, re, runpy, sys

HERE = os.path.dirname(os.path.abspath(__file__))
ASSETS = os.path.normpath(os.path.join(HERE, '../../../unity/Assets')).replace('\\', '/')


def read(path):
    return io.open(path, encoding='utf-8-sig', newline='').read().replace('\r\n', '\n')


def member_end(text):
    """宣言の始めから、その member の終わりまでの文字列（文字列・文字・comment の中の括弧は数えない）。"""
    token = re.compile(r'//[^\n]*|/\*.*?\*/|\$?@"(?:[^"]|"")*"|\$?"(?:\\.|[^"\\])*"|\'(?:\\.|[^\'\\])\'|[()\[\]{};]', re.S)
    depth = 0
    for m in token.finditer(text):
        c = m.group(0)
        if c in '([{':
            depth += 1
        elif c in ')]}':
            depth -= 1
            if c == '}' and depth == 0:
                return text[:m.end()]
        elif c == ';' and depth == 0:
            return text[:m.end()]
    raise AssertionError('member の終わりが無い')


def method(lines, name):
    """attribute と doc comment を除いた、method の行の範囲。"""
    hits = []
    head = r'\s*(public|private|protected|internal|static|async)\b'
    for i, l in enumerate(lines):
        if not re.search(r'\b' + re.escape(name) + r'\s*(<\w+>)?\(', l):
            continue
        # 戻り値の型だけで改行した宣言（名前が次の行の始めに在る）
        if re.match(r'\s*' + re.escape(name) + r'\b', l) and re.match(head + r'.*>\s*$', lines[i - 1]):
            i -= 1
        if re.match(head, lines[i]):
            j = i + member_end('\n'.join(lines[i:])).count('\n')
            hits.append((i, j))
    assert len(hits) == 1, (name, len(hits))
    return hits[0]


def split_args(text):
    out, depth, start, quote, k = [], 0, 0, False, 0
    while k < len(text):
        c = text[k]
        if quote:
            if c == '\\':
                k += 1
            elif c == '"':
                quote = False
        elif c == '"':
            quote = True
        elif c in '([{':
            depth += 1
        elif c in ')]}':
            depth -= 1
        elif c == '<' and re.match(r'<[\w.?]+>', text[k:]):
            depth += 1
        elif c == '>' and depth and re.search(r'<[\w.?]+$', text[:k]):
            depth -= 1
        elif c == ',' and depth == 0:
            out.append(text[start:k].strip())
            start = k + 1
        k += 1
    out.append(text[start:].strip())
    return out


def constraint(c):
    fixed = {'Is.True': 'true', 'Is.False': 'false', 'Is.Null': 'null', 'Is.Zero': '0'}
    if c in fixed:
        return fixed[c]
    m = re.match(r'Is\.EqualTo\((.*)\)$', c, re.S)
    assert m, 'S1 に写せない制約: ' + c
    return m.group(1)


class Body:
    def __init__(self, name, text):
        self.name, self.text = name, text

    def _once(self, old):
        assert self.text.count(old) == 1, (self.name, self.text.count(old), old)

    def r(self, old, new):
        """替える。"""
        self._once(old)
        self.text = self.text.replace(old, new)
        return self

    def all(self, old, new, count):
        assert self.text.count(old) == count, (self.name, self.text.count(old), old)
        self.text = self.text.replace(old, new)
        return self

    def _line(self, anchor):
        self._once(anchor)
        at = self.text.index(anchor)
        start = self.text.rfind('\n', 0, at) + 1
        indent = re.match(r' *', self.text[start:]).group(0)
        return at, start, indent

    def a(self, anchor, *new):
        """anchor の文の終わりの後へ足す。"""
        _, start, indent = self._line(anchor)
        end = self._statement_end(start)
        self.text = self.text[:end] + ''.join('\n' + indent + n for n in new) + self.text[end:]
        return self

    def b(self, anchor, *new):
        """anchor の行の前へ足す。"""
        _, start, indent = self._line(anchor)
        self.text = self.text[:start] + ''.join(indent + n + '\n' for n in new) + self.text[start:]
        return self

    def _statement_end(self, at):
        depth, quote, k = 0, False, at
        while True:
            c = self.text[k]
            if quote:
                if c == '\\':
                    k += 1
                elif c == '"':
                    quote = False
            elif c == '"':
                quote = True
            elif c in '([{':
                depth += 1
            elif c in ')]}':
                depth -= 1
            elif c == ';' and depth <= 0:
                return k + 1
            k += 1

    def s(self, anchor, candidate, what=None, control=None, actual=None):
        """S1: anchor を含む Assert を Continued.Replaced に替える。対照の期待は、元の制約から取る。"""
        self._once(anchor)
        at = self.text.index(anchor)
        start = self.text.rfind('Assert.', 0, at + len(anchor))
        assert start >= 0, (self.name, anchor)
        end = self._statement_end(start)
        assert end > at, (self.name, anchor)
        kind = re.match(r'Assert\.(\w+)\(', self.text[start:]).group(1)
        args = split_args(self.text[start + len(f'Assert.{kind}('):end - 2])
        if kind == 'That':
            subject, value, rest = args[0], control or constraint(args[1]), args[2:]
        elif kind in ('IsTrue', 'IsFalse'):
            subject, value, rest = args[0], 'true' if kind == 'IsTrue' else 'false', args[1:]
        else:
            assert kind == 'AreEqual', kind
            subject, value, rest = args[1], args[0], args[2:]
        assert len(rest) < 2, (self.name, args)
        rest = [re.sub(r'^(?:\w+\.)?(?:Describe|Snapshot)\((.*)\)$', r'\1', x, flags=re.S) for x in rest]  # 状態の写しは記録の名前に入れない
        text = what and '"' + what + '"' or (rest[0] if rest else '"' + subject.replace('\\', '').replace('"', "'") + '"')
        self.text = self.text[:start] + f'Continued.Replaced({text}, {actual or subject}, {control or value}, {candidate});' + self.text[end:]
        return self

    def end(self, *new):
        """本体の最後（閉じ括弧の前）へ足す。"""
        at = self.text.rstrip().rfind('\n') + 1
        indent = re.match(r' *', self.text[at:]).group(0) + '    '
        self.text = self.text[:at] + ''.join(indent + n + '\n' for n in new) + self.text[at:]
        return self


class File:
    all = []

    def __init__(self, path, usings=()):
        self.path = ASSETS + '/' + path
        self.lines = read(self.path).split('\n')
        self.usings, self.out = list(usings), []
        File.all.append(self)

    def m(self, name, edit, new=None, attrs=None, unity=True):
        """name の本体を写し、edit(Body) を当てる。new は新しい名前。attrs が None なら元の attribute を写す。"""
        i, j = method(self.lines, name)
        new = new or name + '_Continued'
        k = i
        while re.match(r'\s*(\[|///|//)', self.lines[k - 1]):
            k -= 1
        head = [l for l in self.lines[k:i] if l.strip().startswith('[')] if attrs is None else ['        ' + a for a in attrs]
        body = Body(name, '\n'.join(self.lines[i:j + 1]))
        body.text = re.sub(r'\b' + re.escape(name) + r'\b', new, body.text, count=1)
        if 'UniTask.ToCoroutine(' in body.text:
            body.r('UniTask.ToCoroutine(', 'Continued.Test(')
        edit(body)
        self.out.append('\n'.join(head + [body.text]))

    def raw(self, text):
        self.out.append(text.strip('\n'))

    def write(self):
        source = read(self.path)
        ns = re.search(r'^namespace ([\w.]+)', source, re.M).group(1)
        cls = os.path.basename(self.path)[:-3].split('.')[0]
        name = self.cls if hasattr(self, 'cls') else cls
        # 元の class を partial にする
        if not re.search(r'\bpartial class ' + name + r'\b', source):
            raw = io.open(self.path, 'rb').read()
            pat = re.compile(rb'\bclass ' + name.encode() + rb'\b')
            assert len(pat.findall(raw)) == 1, name
            io.open(self.path, 'wb').write(pat.sub(b'partial class ' + name.encode(), raw))
        decl = re.search(r'^    ((?:public|internal)[\w ]*?)(?:partial )?class ' + name + r'\b', source, re.M).group(1)
        usings = [l for l in re.findall(r'^using [^;(]+;', source, re.M)]
        for u in ['using OneStarMaker.Tests.SceneSystem.KernelWiring;'] + [f'using {u};' for u in self.usings]:
            if u not in usings:
                usings.append(u)
        usings = [u for u in usings if u != f'using {ns};']
        text = '#nullable enable\n\n' + '\n'.join(usings) + f'\n\nnamespace {ns}\n{{\n' \
            '    // tools/Research/SceneKernelContinued/gen.py が、元の test の本体と差分の一覧から作る。手で直さない。\n' \
            f'    {decl.strip()} partial class {name}\n    {{\n' + '\n\n'.join(self.out) + '\n    }\n}\n'
        out = self.path[:-3] + '.Continued.cs'
        io.open(out, 'w', encoding='utf-8', newline='\n').write(text)
        meta = out + '.meta'
        if not os.path.exists(meta):
            guid = hashlib.md5(out[len(ASSETS):].encode()).hexdigest()
            io.open(meta, 'w', newline='\n').write('fileFormatVersion: 2\nguid: ' + guid + '\n')
        return out


if __name__ == '__main__':
    for f in sorted(glob.glob(HERE + '/edits/*.py')):
        runpy.run_path(f, {'File': File})
    for f in File.all:
        print(os.path.relpath(f.write(), ASSETS), len(f.out))
