# -*- coding: utf-8 -*-
"""
布局校验器（只读）。
用法：
    python bin\\verify-layout.py          检查当前布局是否自洽
    python bin\\verify-layout.py --quiet  只输出结论行（供脚本调用）

判定「程序根」与主程序完全一致：execPath 上两级目录名是 versions 时，
installRoot = 上两级；否则 installRoot = execPath 所在目录。
"""
import importlib.util
import os
import struct
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, '..'))
QUIET = '--quiet' in sys.argv


def _setup_stdout():
    """真控制台走 WriteConsoleW（别动编码）；被重定向时才跟随控制台代码页。
    这样 `一键维护.cmd` 里 `%PY% verify-layout.py` 的输出不会是乱码。"""
    if sys.stdout.isatty():
        if hasattr(sys.stdout, 'reconfigure'):
            sys.stdout.reconfigure(errors='replace')
        return
    try:
        import ctypes
        cp = 'cp%d' % ctypes.windll.kernel32.GetConsoleOutputCP()
        sys.stdout.reconfigure(encoding=cp, errors='replace')
    except Exception:
        try:
            sys.stdout.reconfigure(errors='replace')
        except Exception:
            pass


_setup_stdout()

PROG_FILES = [
    'WorkBuddy.exe',
    'Uninstall WorkBuddy.exe',
    'WorkBuddyUpdateService.exe',
    'RepairApp.exe',
    'RepairApp.exe.config',
    'WorkBuddyShareTarget.msix',
    'activation.record',
]

ok = []
bad = []
warn = []


def good(msg):
    ok.append(msg)
    if not QUIET:
        print('  [OK]   ' + msg)


def fail(msg):
    bad.append(msg)
    print('  [FAIL] ' + msg)


def notice(msg):
    warn.append(msg)
    if not QUIET:
        print('  [WARN] ' + msg)


def _verkey(name):
    """把 '5.13.1' / '22.23.4-6' 之类拆成整数列表，用于数值比较。

    字符串降序会把 '9.9.9' 排在 '10.0.0' 前面（'1' < '9'），于是校验器算出的
    版本与启动器不同，报一个假 FAIL。启动器早已按数值比较，校验器必须同口径。
    """
    return [int(x) if x.isdigit() else -1 for x in re.split(r'[._\-]', name)]


def find_app(versions_dir, record=None):
    """选出「当前版本」目录，口径与 启动器\启动 WorkBuddy.cmd 完全一致：

      1. activation.record 第 4 行 = 主程序自己维护的当前健康版本
      2. 该文件缺失或无效时，枚举 versions\\* 按「主.次.修订」数值取最大
      3. 没有 WorkBuddy-app.exe 的目录一律跳过（解压中断的残留）
    """
    if not os.path.isdir(versions_dir):
        return None

    if record and os.path.isfile(record):
        try:
            with open(record, 'r', encoding='utf-8', errors='replace') as fh:
                lines = fh.read().splitlines()
            if len(lines) >= 4:
                v = lines[3].strip()
                cand = os.path.join(versions_dir, v) if v else None
                if cand and os.path.isdir(cand) and \
                        os.path.isfile(os.path.join(cand, 'WorkBuddy-app.exe')):
                    return cand
        except OSError:
            pass

    try:
        names = sorted(os.listdir(versions_dir), key=_verkey, reverse=True)
    except OSError:
        return None
    for n in names:
        cand = os.path.join(versions_dir, n)
        if os.path.isdir(cand) and os.path.isfile(os.path.join(cand, 'WorkBuddy-app.exe')):
            return cand
    return None


def launcher_path():
    for p in (os.path.join(ROOT, '启动器', '启动 WorkBuddy.cmd'),
              os.path.join(ROOT, '启动 WorkBuddy.cmd')):
        if os.path.isfile(p):
            return p
    return None


def lnk_flags(path):
    """返回 (has_idlist, show_cmd, 可读文本) 或 None。
    lnk 里的 UTF-16 字符串不保证 2 字节对齐，必须 0/1 两个起点都试。"""
    if not os.path.isfile(path):
        return None
    b = open(path, 'rb').read()
    if len(b) < 0x4C:
        return None
    flags = struct.unpack_from('<I', b, 20)[0]
    show = struct.unpack_from('<i', b, 0x3C)[0]
    parts = []
    for off in (0, 1):
        parts.append(b[off:].decode('utf-16-le', 'ignore'))
    try:
        parts.append(b.decode('mbcs', 'ignore'))
    except Exception:
        pass
    return bool(flags & 0x01), show, ''.join(parts)


def main():
    if not QUIET:
        print('WorkBuddy 布局校验')
        print('  程序根：%s' % ROOT)
        print('  ' + '-' * 56)

    # ---------- 1. 判定布局 ----------
    _new_rec = os.path.join(ROOT, '程序', 'activation.record')
    _old_rec = os.path.join(ROOT, 'activation.record')
    app_new = find_app(os.path.join(ROOT, '程序', 'versions'), _new_rec)
    app_old = find_app(os.path.join(ROOT, 'versions'), _old_rec)

    if app_new:
        layout = 'new'
        good('布局：新（程序\\versions）—— 根目录已整理')
    elif app_old:
        layout = 'old'
        notice('布局：旧（根\\versions）—— 整理尚未执行，下次启动会自动整理')
    else:
        layout = 'none'
        fail('两种布局都找不到 WorkBuddy-app.exe（%s / %s）'
             % (os.path.join(ROOT, '程序', 'versions'), os.path.join(ROOT, 'versions')))
        return finish()

    prog_root = os.path.join(ROOT, '程序') if layout == 'new' else ROOT
    app_dir = app_new or app_old

    # ---------- 2. 程序附属文件 ----------
    for f in PROG_FILES:
        p = os.path.join(prog_root, f)
        if os.path.isfile(p):
            good('附属文件 %s' % f)
        elif os.path.isfile(os.path.join(ROOT, f)) and layout == 'old':
            good('附属文件 %s（根目录，旧布局正常位置）' % f)
        else:
            fail('附属文件缺失：%s（应在 %s）' % (f, prog_root))
            continue

    st = os.path.join(prog_root, 'share-target', 'WorkBuddyShareTarget.exe')
    if os.path.isfile(st):
        good('share-target\\WorkBuddyShareTarget.exe')
    else:
        fail('share-target 缺失：%s' % st)

    if os.path.isfile(os.path.join(app_dir, 'resources', 'app.asar')):
        good('app.asar')
    else:
        fail('app.asar 缺失：%s' % os.path.join(app_dir, 'resources', 'app.asar'))

    # ---------- 3. 根目录残留 ----------
    allowed = {'WorkBuddy便携版.exe', 'WorkBuddy.lnk', 'nul'}
    if layout == 'old':
        allowed |= set(PROG_FILES) | {'share-target'}
    try:
        stray = [n for n in os.listdir(ROOT)
                 if os.path.isfile(os.path.join(ROOT, n)) and n not in allowed]
    except OSError as e:
        fail('无法列出根目录：%s' % e)
        stray = []
    if stray:
        notice('根目录还有未归类文件：%s' % ', '.join(sorted(stray)))
    else:
        present = sorted(n for n in allowed
                         if os.path.isfile(os.path.join(ROOT, n)))
        good('根目录文件：%s' % ', '.join(present))

    # ---------- 4. 便携标记 ----------
    marker = os.path.join(ROOT, '.workbuddy', '.wb-portable.marker')
    if os.path.isfile(marker):
        val = open(marker, 'rb').read().decode('utf-8', 'replace').strip()
        if val == 'WB-PORTABLE-1':
            good('便携标记：%s（盘符无关）' % val)
        elif os.path.normcase(val).rstrip('\\') == os.path.normcase(ROOT):
            notice('便携标记仍是旧式绝对路径：%s（正式启动器会自动归一为 WB-PORTABLE-1）' % val)
        else:
            fail('便携标记内容不符：%r（应为 %r）' % (val, ROOT))
    else:
        fail('便携标记缺失：%s' % marker)

    # ---------- 4.5 维护件齐全 ----------
    maint = [
        ('启动准备器', os.path.join(HERE, 'boot-prep.ps1')),
        ('日志回收器', os.path.join(HERE, 'prune-logs.py')),
        ('布局校验器', os.path.join(HERE, 'verify-layout.py')),
        ('盘符路径修复', os.path.join(HERE, 'fix-drive-paths.py')),
        ('本机版本升级', os.path.join(HERE, 'upgrade-from-local.ps1')),
    ]
    missing = [n for n, p in maint if not os.path.isfile(p)]
    if missing:
        fail('维护脚本缺失：%s' % ', '.join(missing))
    else:
        good('维护脚本齐全（%d 件）' % len(maint))

    # ---------- 5. 正式启动器 ----------
    dev1 = os.path.join(ROOT, '.workbuddy', 'device-id')
    dev2 = os.path.join(ROOT, '.workbuddy', 'device-id.machine')
    try:
        a = open(dev1, 'r', encoding='utf-8').read().strip()
        b = open(dev2, 'r', encoding='utf-8').read().strip()
    except OSError as e:
        fail('无法读取设备身份：%s' % e)
    else:
        if not a or a != b:
            fail('device-id 与 device-id.machine 不一致')
        else:
            good('设备身份文件一致：%s' % a)

    drive_root = os.path.splitdrive(ROOT)[0] + os.sep
    launchers = [
        os.path.join(ROOT, 'WorkBuddy便携版.exe'),
        os.path.join(drive_root, 'WorkBuddy便携版.exe'),
    ]
    for p in launchers:
        if not os.path.isfile(p):
            fail('正式启动器不存在：%s' % p)
            continue
        size = os.path.getsize(p)
        if size < 100 * 1024:
            fail('正式启动器体积异常：%s（%d 字节）' % (p, size))
            continue
        try:
            magic = open(p, 'rb').read(2)
        except OSError as e:
            fail('无法读取正式启动器：%s（%s）' % (p, e))
            continue
        if magic != b'MZ':
            fail('正式启动器不是有效 PE 程序：%s' % p)
        else:
            good('正式启动器：%s（%d 字节）' % (p, size))

    return finish()


def finish():
    if bad:
        print('')
        print('结论：%d 项失败，%d 项告警。' % (len(bad), len(warn)))
        return 1
    print('')
    print('结论：通过（%d 项 OK%s）。'
          % (len(ok), '，%d 项告警' % len(warn) if warn else ''))
    return 0


if __name__ == '__main__':
    sys.exit(main())
