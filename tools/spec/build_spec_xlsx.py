#!/usr/bin/env python3
"""PictoArcher の仕様書（docs/PictoArcher_仕様書.xlsx）を作る。

使い方:
    python3 tools/spec/build_spec_xlsx.py            # 作り直す（黄色のセルの書き込みは引き継ぐ）
    python3 tools/spec/build_spec_xlsx.py --fresh    # 書き込みを引き継がずに作り直す

- 内容の正本は docs/superpowers/specs/ の設計書（.md）。仕様を変えるときは、設計書とこのスクリプトを
  同じ PR で直し、このスクリプトで .xlsx を作り直す（.xlsx はバイナリでマージできないため）。
- 黄色のセル（状態、Issue、実績、テストの記録など）は Excel で書き込んでよい。作り直すときに、
  前の .xlsx から同じ行（ID などの鍵が同じ行）の値を引き継ぐ。
- 必要なもの: openpyxl（pip3 install --user openpyxl）
"""
import argparse
import datetime
import math
import os
import sys
import unicodedata

from openpyxl import Workbook, load_workbook
from openpyxl.formatting.rule import CellIsRule, FormulaRule
from openpyxl.styles import Alignment, Border, Font, PatternFill, Side
from openpyxl.utils import get_column_letter
from openpyxl.worksheet.datavalidation import DataValidation

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "docs", "PictoArcher_仕様書.xlsx")

VERSION = "1.26"
BUILT = "2026-12-27"
PROJECT_START = datetime.date(2026, 10, 26)  # 1週目の月曜（スケジュールの入力セル）

FONT = "Yu Gothic"
C_TITLE = "1F3864"
C_HEAD = "2F5597"
C_SECTION = "D9E2F3"
C_INPUT = "FFF2A8"   # 黄色＝書き込むセル
C_EXAMPLE = "EDEDED"  # 記入例の行
C_DONE = "C6EFCE"
C_DOING = "FFEB9C"
C_BAR = "8EA9DB"
C_GRAY = "595959"

THIN = Side(style="thin", color="BFBFBF")
BORDER = Border(left=THIN, right=THIN, top=THIN, bottom=THIN)
WRAP = Alignment(wrap_text=True, vertical="top")
CENTER = Alignment(horizontal="center", vertical="top", wrap_text=True)

STATUS = ["未着手", "作業中", "PR確認中", "済み", "保留"]
OWNERS = ["プログラマー", "全員", "キャラ担当", "スキル系UI担当", "デザイナー（補助）"]

SPEC = "docs/superpowers/specs/2026-10-31-pictoarcher-design-v3.md"
WORLD = "docs/superpowers/specs/2026-10-31-worldview-sf-final.md"
ROADMAP = "docs/superpowers/plans/2026-10-31-roadmap.md"
RULES = "docs/development-rules.md"


def font(bold=False, size=10, color="000000", italic=False):
    return Font(name=FONT, bold=bold, size=size, color=color, italic=italic)


def fill(color):
    return PatternFill("solid", start_color=color, end_color=color)


def text_width(s):
    """全角を2、半角を1として数えた表示幅。"""
    return sum(2 if unicodedata.east_asian_width(ch) in "WFA" else 1 for ch in str(s))


def lines_needed(value, width_chars):
    if value is None or width_chars <= 0:
        return 1
    total = 0
    for part in str(value).split("\n"):
        total += max(1, math.ceil(text_width(part) / max(width_chars - 1, 1)))
    return total


class InputTable:
    """黄色のセルの表。作り直すときに、鍵の列が同じ行の値を前の .xlsx から引き継ぐ。"""

    def __init__(self, sheet, header_row, first, last, key_col, input_cols, append=False):
        self.sheet = sheet
        self.header_row = header_row
        self.first = first
        self.last = last
        self.key_col = key_col
        self.input_cols = input_cols
        self.append = append  # True なら鍵を見ずに行の順で引き継ぐ（テストの記録など）


class Book:
    def __init__(self):
        self.wb = Workbook()
        self.wb.remove(self.wb.active)
        self.sheets = []
        self.inputs = []

    def sheet(self, name, title, source, widths, has_inputs=False):
        s = Sheet(self, name, title, source, widths, has_inputs)
        self.sheets.append(s)
        return s


class Sheet:
    def __init__(self, book, name, title, source, widths, has_inputs):
        self.book = book
        self.name = name
        self.ws = book.wb.create_sheet(name)
        self.widths = widths
        self.ncols = len(widths)
        for i, w in enumerate(widths, start=1):
            self.ws.column_dimensions[get_column_letter(i)].width = w
        self.ws.sheet_view.showGridLines = False
        c = self.ws.cell(row=1, column=1, value=title)
        c.font = font(True, 14, C_TITLE)
        self.ws.row_dimensions[1].height = 24
        if source:
            c = self.ws.cell(row=2, column=1, value="もと：" + source)
            c.font = font(size=9, color=C_GRAY)
        self.row = 3
        if has_inputs:
            c = self.ws.cell(row=3, column=1, value="黄色のセルだけ書き込む。ほかのセルは数式か仕様の文。")
            c.font = font(size=9, color=C_GRAY)
            c.fill = fill(C_INPUT)
            self.row = 4
        self.row += 1

    def cell(self, row, col, value, **kw):
        c = self.ws.cell(row=row, column=col, value=value)
        c.font = kw.get("font", font())
        c.alignment = kw.get("align", WRAP)
        if "fill" in kw:
            c.fill = kw["fill"]
        if kw.get("border"):
            c.border = BORDER
        if "fmt" in kw:
            c.number_format = kw["fmt"]
        return c

    def span_width(self, col_from, col_to):
        return sum(self.widths[col_from - 1:col_to])

    def heading(self, text):
        if self.row > 5:
            self.row += 1
        r = self.row
        for col in range(1, self.ncols + 1):
            self.ws.cell(row=r, column=col).fill = fill(C_SECTION)
        self.cell(r, 1, text, font=font(True, 11, C_TITLE))
        self.ws.row_dimensions[r].height = 20
        self.row += 1
        return r

    def para(self, text, bold=False, color="000000"):
        r = self.row
        self.ws.merge_cells(start_row=r, start_column=1, end_row=r, end_column=self.ncols)
        self.cell(r, 1, text, font=font(bold, 10, color))
        self.ws.row_dimensions[r].height = 15 * lines_needed(text, self.span_width(1, self.ncols))
        self.row += 1
        return r

    def bullets(self, items):
        for item in items:
            self.para("・" + item)

    def table(self, headers, rows, input_cols=(), center_cols=(), formats=None, row_fills=None,
              key_col=None, append=False, freeze=False):
        """表を書く。input_cols は1始まりの列番号。戻り値は (見出しの行, 最初の行, 最後の行)。"""
        formats = formats or {}
        hr = self.row
        for i, h in enumerate(headers, start=1):
            self.cell(hr, i, h, font=font(True, 10, "FFFFFF"), fill=fill(C_HEAD), border=True, align=CENTER)
        self.ws.row_dimensions[hr].height = 15 * max(lines_needed(h, self.widths[i - 1]) for i, h in enumerate(headers, 1))
        r = hr
        for idx, values in enumerate(rows):
            r += 1
            n_lines = 1
            for i in range(1, len(headers) + 1):
                v = values[i - 1] if i - 1 < len(values) else None
                c = self.cell(r, i, v, border=True, align=CENTER if i in center_cols else WRAP)
                if i in formats:
                    c.number_format = formats[i]
                if i in input_cols:
                    c.fill = fill(C_INPUT)
                elif row_fills and row_fills.get(idx):
                    c.fill = fill(row_fills[idx])
                if not (isinstance(v, str) and v.startswith("=")):
                    n_lines = max(n_lines, lines_needed(v, self.widths[i - 1]))
            self.ws.row_dimensions[r].height = 15 * n_lines + 2
        first, last = hr + 1, r
        if freeze:
            self.ws.freeze_panes = self.ws.cell(row=hr + 1, column=1)
        if input_cols and (key_col or append):
            self.book.inputs.append(InputTable(self.name, hr, first, last, key_col, list(input_cols), append))
        self.row = r + 1
        return hr, first, last


def link(sheet, row, col, target):
    c = sheet.ws.cell(row=row, column=col)
    c.hyperlink = "#'{}'!A1".format(target)
    c.font = font(color="0563C1")
    c.font = Font(name=FONT, size=10, color="0563C1", underline="single")


def add_list_validation(ws, values, ref):
    dv = DataValidation(type="list", formula1='"' + ",".join(values) + '"', allow_blank=True)
    dv.error = "一覧から選んでください"
    dv.prompt = "一覧から選ぶ"
    ws.add_data_validation(dv)
    dv.add(ref)


# ---------------------------------------------------------------- 各シート


def build_cover(b):
    s = b.sheet("表紙", "PictoArcher 仕様書（完全版）", None, [22, 40, 60])
    s.row = 3
    rows = [
        ("版", VERSION, "設計書 第3版・世界観 確定版・ロードマップ 第3版 にもとづく"),
        ("作成日", BUILT, ""),
        ("編集する人", "プログラマー（山田）", "ほかの人は Issue か PR のコメントで直してほしい所を伝える"),
        ("作り方", "python3 tools/spec/build_spec_xlsx.py", "Excel で直接直さず、スクリプトを直して作り直す（黄色のセルは除く）"),
        ("内容の正本", SPEC, "食い違ったら設計書（.md）が正しい。仕様を変える PR では両方を直す"),
        ("世界観", WORLD, ""),
        ("ロードマップ", ROADMAP, ""),
        ("開発の規則", RULES, "命名、構成、Issue、ブランチ、PR、マージ、Claude の使い方"),
        ("進み具合の正本", "GitHub の Issue と PR", "作業工程シートの「状態」はプログラマー（山田）が毎週 Issue から写す"),
    ]
    s.table(["項目", "内容", "メモ"], rows)

    s.heading("表記の凡例")
    s.table(["表記", "意味", ""], [
        ("【決定】", "チームで決めたこと。Claude の判断では変えない", ""),
        ("【提案】", "Claude が提案し、チームが受け入れたこと。プレイテストで変えてよい", ""),
        ("【仮】", "まだ決まっていないこと（未決定シート）", ""),
        ("黄色のセル", "書き込んでよいセル（状態、Issue 番号、実績、テストの記録、チェック）", ""),
        ("灰色の行", "記入例。消さずに残す", ""),
    ], row_fills={3: C_INPUT, 4: C_EXAMPLE})

    s.heading("シートの一覧（名前をクリックすると開く）")
    hr, first, _ = s.table(["シート", "中身", "設計書"], SHEET_INDEX)
    for i, (name, _, _) in enumerate(SHEET_INDEX):
        link(s, first + i, 1, name)


SHEET_INDEX = [
    ("概要", "目的、前提、コンセプト、ゴール、やらないこと、失敗とみなすこと、制約", "§1〜§3"),
    ("操作と武器", "操作、自動射撃、武器3種", "§4"),
    ("文字ゼロ", "文字ゼロのルール、色の意味、ボタンの記号", "§5"),
    ("進行フロー", "起動からクリア・死亡まで、1ウェーブの流れ、障害物、レベルアップ、保存", "§6"),
    ("ウェーブ構成", "50ウェーブの種類、照明、出てくる敵", "§6・§8、世界観 §2"),
    ("チュートリアル", "ウェーブ0の5段階", "§7"),
    ("敵とボス", "敵10種、中ボス、ボス2種、予兆、姿、コードの名前", "§8、世界観 §3"),
    ("強化", "強化15種・カード26枚、SkillId、上限", "§9、ロードマップ"),
    ("画面表示", "HUD と画面の一覧", "§10・§6"),
    ("画面構成", "画面ごとの配置の図（箱と円の簡単な図）", "§6・§10"),
    ("絵の方針", "ドット絵はキャラだけ、UI の絵、カード、取り込み、フリー素材", "§11、世界観 §6"),
    ("世界観", "フィールド、照明、プレイヤーと武器の見た目", "世界観 §1〜§3"),
    ("技術方針", "Unity の構成、レイヤー、コードの名前", "§12、ロードマップ"),
    ("分担", "担当（6週目からプログラマーは1人）", "§13、世界観 §4・§5・§7"),
    ("工数_プログラマー", "A・B・C の見積もりと実績、計画1のタスク", "§13、計画1"),
    ("工数_絵", "キャラ担当・スキル系UI担当の工数と対策、フリー素材", "世界観 §4〜§7"),
    ("スケジュール", "8週間の予定と期限（開始日から日付を出す）", "§13"),
    ("作業工程", "全タスクの担当・週・状態・Issue とガントチャート", "ロードマップ、計画1"),
    ("削る順と足す候補", "遅れたときに削る順、手が空いたら足す候補、テストの準備", "§13"),
    ("合格ライン", "毎週のプレイテストの基準と記録", "§15"),
    ("未決定と任せること", "まだ決まっていないこと、作る人に任せること", "§16・§18、世界観 §8・§9"),
    ("開発ルール", "命名、構成、Issue、ブランチ、PR、マージの要約", "development-rules.md"),
    ("Claude利用チェックリスト", "重複作業を防ぐための確認項目", "development-rules.md、CLAUDE.md"),
    ("変更履歴", "この仕様書の版", ""),
]


def build_overview(b):
    s = b.sheet("概要", "概要（目的・ゴール・制約）", SPEC + " §1〜§3", [26, 70, 22])
    s.heading("§1 目的と理由")
    s.table(["項目", "内容", "出所"], [
        ("作るもの", "アーチャー伝説（Archero）型のローグライトアクションを、文字を一切使わずに作る", "【決定】"),
        ("前提1", "文字ゼロ（数字・記号・ピクトグラムは使ってよい）", "【決定】"),
        ("前提2", "初見で分かる（説明なしで遊び始められる）", "【決定】"),
        ("前提3", "動かして面白い（触った瞬間に気持ちいい）", "【決定】"),
        ("見た目と仕組み", "見た目はヴァンサバのような2Dドット絵、仕組みはアーチャー伝説。敵の数は少なめにし、1体ずつの動きと予兆を見て避ける遊びにする", "【決定】"),
        ("絵", "ドット絵にするのはキャラクター（プレイヤー、敵、中ボス、ボス）だけ。カード、アイコン、ボタンなどの UI は普通の2Dの絵で作る", "【決定】"),
        ("世界観", "SF（ロボット系）。主人公はパワースーツを着た兵士", "【決定】"),
        ("コンセプト", "撃ちながら避け続ける。強くなるほど弾が目に見えて増える。強化の結果が必ず画面上の見た目の変化として現れる", "【提案】"),
    ])
    s.heading("§2 ゴール")
    s.bullets([
        "1つのステージ（50ウェーブ）を、説明なしで最初から最後まで遊び切れる【決定】",
        "初見の人が合格ライン（合格ラインシート）を満たす",
    ])
    s.heading("§2 やらないこと（8週間の範囲外）")
    s.bullets([
        "2つ目のステージ【決定】",
        "スマホ・タブレットへの対応（のちに iPad・iPhone へ対応させるので、画面は 9:16 で作っておく）",
        "オンライン要素（ランキングもこの PC の中だけ）、課金や広告、装備、図鑑、デイリー要素",
        "敵の大群（画面を埋める数十体〜百体の敵）【決定】",
        "天使（ボスのあとに出る味方）【決定】",
        "プレイ中の武器の切り替え（武器は最初に1つ選ぶ）【決定】",
        "プレイ途中の保存（1回のプレイは通しで遊ぶ）【提案】",
        "🏹強化（ホームでの永続強化）。手が空いたら足す候補にする【提案】（⚙ 設定画面は音量だけを前倒しで作った）",
    ])
    s.heading("§2 失敗とみなすこと（動いていても失敗）")
    s.bullets([
        "画面のどこかに文字が1つでも出る（ロゴ、素材、エラー表示。ウィンドウタイトルの扱いは文字ゼロシート）",
        "初見の人が「何をすればいいの？」と口にする",
        "強化を選んでも何が変わったか分からない",
        "50ウェーブの途中で「同じことの繰り返し」に感じて飽きる【提案】",
    ])
    s.heading("§3 制約")
    s.table(["項目", "内容", "出所"], [
        ("人数", "プログラマー3人（6週目から1人。3人の作業をすべて山田が受け持つ）、スキル系UI担当1人、キャラ担当1人、デザイナー（補助）1人", "【決定】"),
        ("期間", "8週間", "【決定】"),
        ("作業日", "全員、週3日くらい（授業などがあるため）。1人が8週間に使える作業日は 24人日（週3日×8週）。6週目からプログラマーは週5日で、6〜8週目に使える作業日は 15人日（週5日×3週）", "【決定】／【提案】24人日・15人日"),
        ("新しい絵の期限", "新しい絵を入れられるのは7週目の終わりまで。絵の担当が新しい絵に使えるのは 21人日 まで。8週目の3日は直しと統一だけ", "【提案】"),
        ("Claude の利用", "プログラマーは全員 Claude を使って作る", "【決定】"),
        ("エンジン", "Unity 6（6000.5.10f1、全員このバージョンに固定）", "【決定】Unity／【提案】版"),
        ("対象", "PC。画面は 9:16 の縦長（1080×1920 基準）。ウィンドウは 540×960 が初期値。全画面では整数倍で拡大し、左右は黒い帯。のちに iPad・iPhone へ対応させるため 9:16 で作る（UI は画面の端を基準に置き、端に余白をとる）", "【決定】PC・9:16・のちに iPad と iPhone／【提案】解像度"),
        ("アート", "キャラ担当はプレイヤーと敵だけを描く。背景とエフェクトはフリー素材", "【決定】"),
        ("管理", "git＋GitHub（非公開リポジトリ）", "【決定】"),
    ])


def build_controls(b):
    s = b.sheet("操作と武器", "操作と武器", SPEC + " §4", [18, 50, 26, 22])
    s.heading("操作")
    s.table(["操作", "内容", "出所", ""], [
        ("移動", "WASD／矢印キー、またはマウス左ボタンを押したままドラッグ（押した位置が仮想スティックの中心）", "【提案】", ""),
        ("射撃", "常に自動射撃。移動中も撃てる。一番近い敵を自動で狙う", "【決定】移動中も可／【提案】自動照準", ""),
        ("武器を選ぶ", "プレイを始める前に、3種から1つ選ぶ。プレイ中は変えない", "【決定】", ""),
        ("カード選択", "クリック、または 1 2 3 キー", "【提案】", ""),
        ("一時停止", "Esc で ⏸", "【提案】", ""),
    ])
    s.bullets([
        "移動中の連射速度は調整値（初期値は止まっているときと同じ 100%）【提案】",
        "敵がいないときは撃たない【提案】",
        "被弾したら短い無敵時間（点滅）【提案】",
    ])
    s.heading("武器（3種）【決定】種類・選び方／【提案】撃ち方")
    s.table(["武器", "撃ち方", "得意なこと", "連射（目安）"], [
        ("銃（WeaponId.Shot）", "光弾を1発ずつまっすぐ撃つ", "どんな場面でも使いやすい", "速い（基準）"),
        ("レーザー（WeaponId.Beam）", "一瞬だけ直線の光線を出す。最初に当たった敵で止まる（ピアッシングを取ると、近い順に「すり抜けの数＋1」体まで貫く。今のカードは 99 なので、線の上の敵をほぼすべて貫く）", "一列に並んだ敵", "遅め"),
        ("ランチャー（WeaponId.Blast）", "小型の弾を撃ち、当たると爆発して周りの敵にも当たる（範囲攻撃）", "固まった敵", "遅い"),
    ])
    s.bullets([
        "武器はホームで選ぶ。3つの武器の絵（縦長のカード）を並べ、押した武器に印を付け、上の枠でその武器の攻撃をループで見せる（枠は戦いの画面を縦長のまま縮めたもの。同じ床と壁、下にプレイヤー、上に的の敵。値は戦いと同じ武器の定義）。▶ で選んだ武器のままプレイが始まる。ホームを開いたときは前回選んだ武器（はじめては銃）が選ばれている【提案】",
        "初回から3つの武器を選べる。チュートリアルは選んだ武器で遊ぶ【提案】",
        "強化は3種すべての武器に効く。武器ごとの細かい見え方（例：レーザーの ⟲ は壁で光線が折れる）はプログラマーが決める",
        "レーザーは、ピアッシングを取るまでは最初に当たった敵で止まり、その敵だけに当たる。ピアッシングを取ると、近い順に「すり抜けの数＋1」体まで貫き、上限まで当たったら最後の敵で止まる。今のカードは 99 なので、線の上の敵をほぼすべて貫く（レーザーでもピアッシングは候補に出る）【決定】8週目の動作テストで変更",
        "数値（攻撃力、連射、射程、爆発の広さ）は ScriptableObject の調整値にする",
    ])


def build_no_text(b):
    s = b.sheet("文字ゼロ", "文字ゼロのルール（全員必読）", SPEC + " §5、CLAUDE.md", [22, 74, 14])
    s.para("前の版から変えない。【決定】 ただし、タイトル画面のゲームの名前だけは文字を使ってよい（2026-12-10、下の「例外」）。Claude にも同じルールを守らせる（CLAUDE.md に同じ表がある）。", bold=True)
    s.heading("ルール")
    s.table(["項目", "ルール", "出所"], [
        ("禁止", "アルファベット・ひらがな・カタカナ・漢字すべて。LV HP BOSS x2 s（秒）などの略語・単位も禁止", "【決定】"),
        ("例外", "タイトル画面のゲームの名前（PICTO GUNMAN）だけは文字を使ってよい。字はロゴの絵（スプライト）に描き、TextMeshPro のフォントアセットには入れない。タイトル画面のほかの所（TAP、START など）とほかの画面は今までどおり禁止", "【決定】"),
        ("代わりの表記", "レベル ★5／倍率 ×2／時間 ⏱ 30（分と秒は ⏱ 23:45）／割合 +20%／進行 23/50", "【決定】"),
        ("色の意味", "赤＝危険・攻撃／緑＝回復／黄＝コイン・経験値／青＝防御・氷／紫＝レア。この5色は UI・拾うもの・エフェクトの意味だけに使い、敵の体の主な色やフィールドの照明には使わない（敵は灰・白・黒・茶・桃などから選ぶ。プレイヤーの弾は白）", "【提案】"),
        ("予兆", "敵の攻撃は必ず先に赤い線・赤い円で予告する", "【決定】"),
        ("操作の案内", "手・矢印キー・マウスの絵のアニメで見せる。キーの絵に英字（W A S D、Esc など）を描かない", "【決定】"),
        ("絵文字", "フォントで出さない。すべてスプライト画像（UI の絵）で用意する", "【決定】"),
        ("フォント", "TextMeshPro のフォントアセットには数字と記号だけを登録する。UI の絵に合う、読みやすいフォントを使う（ピクセルフォントでなくてよい）", "【提案】"),
        ("ボタン", "▶ 開始／⏸ 一時停止／↻ やり直し／🏠 ホーム／⚙ 設定／🔒 ロック中／🔊 音量", "【決定】"),
        ("素材", "取り込む前に文字が入っていないか確認する（UIパックの「PLAY」、看板、ロゴ、背景の張り紙や画面の表示など）", "【決定】"),
        ("ウィンドウ・起動画面", "ウィンドウタイトルとアプリ名は OS が表示するもので画面内ではないため対象外。Unity のスプラッシュ画面は、出せない場合の扱いをチームで判断する", "【提案】"),
        ("開発ビルド", "開発ビルドやデバッグ表示でも画面に文字を出さない。ログはコンソールだけ", "【提案】"),
    ])
    s.heading("色の意味（見本）")
    _, first, _ = s.table(["色", "意味", "見本"], [
        ("赤", "危険・攻撃（予兆の線と円、ダメージ）", ""),
        ("緑", "回復", ""),
        ("黄", "コイン・経験値", ""),
        ("青", "防御・氷", ""),
        ("紫", "レア", ""),
    ])
    for i, color in enumerate(["E53935", "43A047", "FDD835", "1E88E5", "8E24AA"]):
        s.ws.cell(row=first + i, column=3).fill = fill(color)
    s.heading("属性の色【提案】（毒は【仮】）")
    s.bullets([
        "炎は赤、氷は青（5色の意味と合う）",
        "雷は黄色だと「コイン・経験値」と見分けにくいので、白い稲妻にする",
        "毒の色はまだ決めない（未決定シート）。紫はレア、緑は回復と重なるので注意する",
    ])
    s.heading("画面で使う記号")
    s.table(["記号", "意味", "使う所"], [
        ("▶", "開始・再開", "ホーム、一時停止"),
        ("⏸", "一時停止", "HUD の右上"),
        ("↻", "やり直し（同じ武器で）", "クリア、死亡、一時停止"),
        ("🏠", "ホーム", "クリア、死亡、一時停止"),
        ("🔊", "音量（効果音）", "設定の画面の効果音の行。0 のときは × 付きの消音の絵"),
        ("♪", "曲の音量", "設定の画面の曲の行。0 のときは × 付きの消音の絵"),
        ("− ＋", "下げる・上げる", "設定の画面の音量（0〜10 の段階を高さの違う10本の棒で見せる）"),
        ("←", "閉じる（戻る）", "設定の画面"),
        ("⚙", "設定", "ホームの右上、一時停止（設定の画面を開く）"),
        ("🔒", "ロック中", "必要になったら"),
        ("🏆", "クリア・ランキング", "クリア画面、ホームの左上（ランキングを開く）、ランキングのクリアした記録"),
        ("∞", "エンドレス（50 のあと）", "51 から先へ進んだときの到達ウェーブ（クリア画面、ホームの最高記録、ランキング）"),
        ("🥇 🥈 🥉", "1〜3位", "ランキング（4位からは数字）"),
        ("💀", "死亡／ボス", "死亡画面、ボスの HP バー"),
        ("⚠", "中ボスが来る", "中ボスのウェーブの前"),
        ("⏱", "時間", "ホームの最短タイム、クリアタイム、時間制限型の残り秒数"),
        ("★", "レベル・重ね取りの段階", "経験値バー、カード"),
        ("×", "倍率", "必要なとき"),
        ("♥", "HP", "強化のアイコン、全部上限のときのカード"),
        ("! （赤い円の中）", "敵が出る場所", "ウェーブの始め、雑魚を呼ぶ攻撃"),
    ], center_cols=(1,))


def build_flow(b):
    s = b.sheet("進行フロー", "ゲーム進行フロー", SPEC + " §6", [22, 70, 18])
    s.heading("画面の流れ")
    s.table(["画面", "出すもの", "次へ"], [
        ("起動", "起動するたびにタイトル（ゲームの名前の文字、ピクトグラムの人の絵と ▶）を出し、どこを押してもホームへ。初めてのプレイはチュートリアル（ウェーブ0、ホームで選んだ武器）から", "タイトル／ホーム"),
        ("ホーム", "上から、選んだ武器の攻撃の実演（ループ）、武器3つ（銃／レーザー／ランチャー。前回の武器に印）、▶、これまでの最高記録 37/50（クリア済みなら ⏱ 最短タイム。51 から先へ進んだことがあれば ∞ と最高のウェーブ）。左上の 🏆 でランキング、右上の ⚙ で設定を重ねて開く", "武器 → 印と実演が替わる／▶ → プレイ／🏆 → ランキング／⚙ → 設定"),
        ("ランキング", "上位10件（🥇🥈🥉 か順位の数字、クリアした記録は 🏆 ⏱ 時間（51 から先へ進んだ記録は 🏆 の代わりに ∞ と到達ウェーブ）、ほかは 23/50、武器の絵）。記録のない枠は薄く出す。下に統計（▶ 遊んだ回数、🏆 クリアした回数、💀 倒した数、⏱ 遊んだ時間）", "🏠 か Esc → ホーム"),
        ("設定", "曲（♪）と効果音（🔊）の2行。− と ＋ で 0〜10 の段階を上げ下げし、すぐ音が変わる。0 で消音の絵。ホームの ⚙ と一時停止の ⚙ から重ねて開く", "← か Esc → 開いた画面へ（閉じたときに保存）"),
        ("プレイ", "1つのフィールドで 50ウェーブ。障害物の並びはウェーブごとに変わる。50 をクリアしても止まらず、休みのあとに 51 から続く（エンドレス）", "クリア（エンドレスで倒れたときも）／死亡"),
        ("クリア", "🏆 ＋ ⏱ クリアタイム ＋ 獲得コイン（51 から先へ進んでいたら ∞ と到達ウェーブ）", "↻／🏠"),
        ("死亡", "💀 → 到達ウェーブ 23/50 と、選んだ武器と取得した強化のアイコン", "↻／🏠"),
    ])
    s.bullets([
        "仕様メモの「総ステージ数 50」は、この 50ウェーブのこと【決定】",
        "フィールドは1画面に収まる広さで、カメラは動かない【決定】",
        "今のウェーブの敵を全部倒すと、同じフィールドに次のウェーブの敵が出てくる【決定】",
        "↻ やり直しは、同じ武器でもう一度始める。武器を変えたいときは 🏠 から【提案】",
        "死亡するとそのプレイは終わり、強化はリセット【提案】",
        "1回のプレイ（50ウェーブ）は 20〜30分が目安（1ウェーブ平均 30秒前後）【提案】",
        "50 をクリアしたら（クリアタイムを決めて）止まらずに 51 から続ける。51 からはウェーブ 26〜50 の組をくり返し、敵の HP と攻撃の倍率と段階の数はウェーブの番号のまま伸びる（下がらない）。照明は最後の段階のまま【決定】",
        "エンドレスで倒れたらクリアとして終わる（⏱ は 50 のクリアタイム、∞ と到達ウェーブを出す）。50 のクリアのあとに ⏸ の 🏠 か ↻ でやめたら、そこで終えたことにして記録し結果へ【決定】",
    ])
    s.heading("保存【提案】")
    s.table(["保存するもの", "内容", "形式"], [
        ("最高到達ウェーブ", "ホームに 37/50 の形で出す。クリアしていれば 50 を超えてよい（エンドレス。ホームに ∞ と数で出す）", "JSON ファイル"),
        ("最短クリアタイム", "クリア済みならホームに ⏱ で出す", "JSON ファイル"),
        ("コイン", "獲得したコインの合計", "JSON ファイル"),
        ("前回選んだ武器", "ホームを開いたときに選んでおく（印と実演）", "JSON ファイル"),
        ("チュートリアルを終えたか", "終えていれば次からウェーブ1で始める", "JSON ファイル"),
        ("ランキング", "この PC だけの上位10件（到達ウェーブ、クリアしたか、時間、武器）。先まで進んだ順（エンドレスの到達ウェーブも数える）、同じウェーブならクリアが先、それも同じなら速い順。時間はクリアなら 50 のクリアタイム。チュートリアルで終わったプレイは入れない", "JSON ファイル"),
        ("プレイの統計", "遊んだ回数、クリアした回数、倒した敵の合計、遊んだ時間の合計", "JSON ファイル"),
        ("音量", "曲と効果音、それぞれ 0〜10 の10段階", "JSON ファイル"),
    ])
    s.heading("1ウェーブの流れ【提案】")
    s.table(["順", "内容", ""], [
        ("1", "敵が出る位置に赤い ! 円 → 敵が出現", ""),
        ("2", "戦闘", ""),
        ("3", "全滅 → 経験値とコインが自分に吸い寄せられる", ""),
        ("4", "約1.5秒の休み。この間に障害物の並びを次のパターンに変え、画面上部の 23/50 が 24/50 に変わる → 1 に戻る", ""),
    ], center_cols=(1,))
    s.heading("障害物のパターン【決定】数パターン・ウェーブごとに切り替え／【提案】中身")
    s.bullets([
        "障害物の並びを 6パターン 用意する（数は調整してよい）。どのウェーブでどのパターンを使うかは WaveDefinition（ScriptableObject）に書く",
        "切り替えは休みの間に行う。今の障害物が消え、新しい障害物の位置に薄い影を約0.5秒出してから現れる",
        "新しい障害物がプレイヤーと重なる場合は、プレイヤーが離れるまでその障害物だけ出さない（閉じ込めない）",
        "ボスと中ボスのウェーブは、障害物の少ないパターンを使う",
        "障害物の絵はフリー素材（コンテナ、柱、機械の箱）。どのパターンも、通れない袋小路を作らない",
    ])
    s.heading("レベルアップ【決定】自己強化系／【提案】流れ")
    s.bullets([
        "経験値バーが満タン → 時間停止 → カード3枚 → 1枚選ぶと再開。ウェーブの途中でも発生する",
        "50ウェーブで 20回前後のレベルアップが目安（調整値）",
        "全部の強化が上限に達したら、カードは ♥回復 と コイン に置き換える",
    ])
    s.heading("一時停止メニュー【提案】")
    s.para("▶ 再開／↻ やり直し／🏠 ホーム／⚙ 設定（音量。設定の画面を重ねて開く）")


WAVE_NEW_ENEMIES = {
    1: ("単発攻撃型", 1),
    2: ("接触攻撃型", 1),
    6: ("三発扇型", 1),
    7: ("自爆型", 1),
    11: ("単発範囲型", 1),
    12: ("ハンマー回転型", 1),
    16: ("五発連射型", 1),
    17: ("地面燃焼型", 1),
    21: ("落雷型", 1),
    22: ("時間制限型", 1),
}
# 5ウェーブで1組の雑魚 A・B（設計書 §6）。26〜50 は組み合わせを入れ替えた2周目（雑魚はすべて強化版）
WAVE_GROUPS = [
    ("単発攻撃型", "接触攻撃型"), ("三発扇型", "自爆型"), ("単発範囲型", "ハンマー回転型"),
    ("五発連射型", "地面燃焼型"), ("落雷型", "時間制限型"),
    ("単発攻撃型", "自爆型"), ("三発扇型", "ハンマー回転型"), ("単発範囲型", "地面燃焼型"),
    ("五発連射型", "時間制限型"), ("落雷型", "接触攻撃型"),
]
# 組の中の回ごとの A・B の数（5回目は中ボス・ボス＋A・B）。ウェーブの倍率を掛ける
WAVE_GROUP_COUNTS = [(3, 0), (0, 3), (3, 1), (1, 3), (1, 1)]


def wave_scale(n):
    return 1 if n <= 10 else 2 if n <= 25 else 3


def wave_group_text(n):
    a_name, b_name = WAVE_GROUPS[(n - 1) // 5]
    a, b = WAVE_GROUP_COUNTS[(n - 1) % 5]
    k = wave_scale(n)
    parts = []
    if a:
        parts.append("{}×{}".format(a_name, a * k))
    if b:
        parts.append("{}×{}".format(b_name, b * k))
    text = "、".join(parts)
    return text + ("（強化版）" if n >= 26 else "")
LIGHTING = [
    (10, "通常の白い照明"),
    (20, "薄暗い照明"),
    (30, "暗い紺色の照明"),
    (40, "照明がゆっくり明滅する"),
    (50, "地上から差し込む街の淡い光"),
]


def wave_kind(n):
    if n == 50:
        return "最後のボス"
    if n % 10 == 0:
        return "ボスA"
    if n % 10 == 5:
        return "中ボス"
    return "通常"


def wave_note(n, kind):
    if kind == "中ボス":
        k = (n - 5) // 10 + 1
        base = "出る前に ⚠ が点滅。HPが減ると分裂する"
        return base if k == 1 else "{}（{}回目：HP・速さ・分裂の数を上げる）".format(base, k)
    if kind == "ボスA":
        return {
            10: "💀付きHPバー。突進（赤い線）／雑魚を呼ぶ（赤い ! 円）",
            20: "10 の攻撃に、範囲攻撃（赤い円）を足す",
            30: "HP と速さを上げ、攻撃の間隔を短くする",
            40: "HP と速さを上げ、攻撃の間隔を短くする",
        }[n]
    if kind == "最後のボス":
        return "突進／弾幕（光ってから）／雑魚を呼ぶ。HPが半分を切ると色と光り方が変わり、間隔が短くなる"
    return ""


def wave_content(n, kind):
    note = wave_note(n, kind)
    group = wave_group_text(n)
    if kind == "通常":
        return group
    return "{}。組の攻撃を借りるギミック。＋{}".format(note, group)


def build_waves(b):
    s = b.sheet("ウェーブ構成", "50ウェーブの構成", SPEC + " §6・§8、" + WORLD + " §2", [9, 12, 20, 24, 10, 10, 50, 18])
    s.para("【決定】ボス2種・中ボス1種・天使なし／【提案】出る場所。ウェーブ0はチュートリアル（チュートリアルシート）。雑魚は5ウェーブで1組の2種類（A・B）。組の中の並びは A×3 → B×3 → A×3＋B×1 → A×1＋B×3 → 中ボス・ボス＋A×1＋B×1【決定】。数の倍率（1〜10 は ×1、11〜25 は ×2、26〜50 は ×3）は調整値。ウェーブの資産はエディタのメニュー PictoArcher/Waves/Generate AB Groups で作り直せる。")
    s.heading("種類の数（数式）")
    sum_row = s.row
    s.table(["種類", "数", "", "", "", "", "", ""], [
        ("通常", None), ("中ボス", None), ("ボスA", None), ("最後のボス", None), ("合計", None),
    ])
    s.heading("ウェーブごと")
    rows = []
    for n in range(1, 51):
        kind = wave_kind(n)
        light = next(t for top, t in LIGHTING if n <= top)
        new, count = WAVE_NEW_ENEMIES.get(n, ("", 0))
        obstacle = "少ないパターン" if kind != "通常" else "6パターンから選ぶ"
        rows.append([n, kind, light, new, count, None, wave_content(n, kind), obstacle])
    hr, first, last = s.table(
        ["ウェーブ", "種類", "照明", "この波から出る敵", "新しい種類", "そろった種類", "中身", "障害物"],
        rows, center_cols=(1, 2, 5, 6), freeze=True)
    for r in range(first, last + 1):
        s.ws.cell(row=r, column=6, value="=SUM($E${}:E{})".format(first, r))
        s.ws.cell(row=r, column=6).font = font()
    s.ws.auto_filter.ref = "A{}:H{}".format(hr, last)
    # 種類の数
    for i, kind in enumerate(["通常", "中ボス", "ボスA", "最後のボス"]):
        s.ws.cell(row=sum_row + 1 + i, column=2, value='=COUNTIF($B${}:$B${},A{})'.format(first, last, sum_row + 1 + i))
    s.ws.cell(row=sum_row + 5, column=2, value="=SUM(B{}:B{})".format(sum_row + 1, sum_row + 4))
    boss_fill = {"中ボス": "E2EFDA", "ボスA": "FCE4D6", "最後のボス": "F8CBAD"}
    for r in range(first, last + 1):
        kind = s.ws.cell(row=r, column=2).value
        if kind in boss_fill:
            for col in range(1, 9):
                s.ws.cell(row=r, column=col).fill = fill(boss_fill[kind])


def build_tutorial(b):
    s = b.sheet("チュートリアル", "チュートリアル（ウェーブ0）【提案】", SPEC + " §7", [8, 60, 40])
    s.para("武器はホームで選んだもので遊ぶ。案内の絵はプレイヤーが一度その操作をしたら消える。2回目以降の起動では出さない。")
    s.table(["段階", "起きること", "覚えること"], [
        ("1", "敵1体だけ。矢印キーとマウスの絵がアニメで動きを見せる → プレイヤーが動く", "動かし方"),
        ("2", "近づくと自動で弾が飛ぶ", "撃つのは自動"),
        ("3", "1体目を倒すと必ずレベルアップ", "カード選択を一度体験する"),
        ("4", "2体目は弾を撃つ敵。赤い予兆線を見せる", "赤い線を見て避ける"),
        ("5", "倒すと 1/50 が出て、そのままウェーブ1が始まる", "ウェーブの表示"),
    ], center_cols=(1,))
    s.heading("関係する決まり")
    s.bullets([
        "操作案内の絵は、3週目のテストに間に合うよう最小版を先に入れる（スキル系UI担当、2週目）",
        "キーの絵に英字を描かない（文字ゼロ）",
        "チュートリアルとカードの実演アニメと予兆は、遅れても削らない（削る順シート）",
    ])


def build_enemies(b):
    s = b.sheet("敵とボス", "敵とボス", SPEC + " §8、" + WORLD + " §3、" + ROADMAP,
                [7, 13, 30, 24, 8, 24, 24, 15, 12])
    s.para("敵は「役割」で決め、見た目は世界観で決める。数値（HP・攻撃力・速度・出現数・時間制限の秒数）はすべて ScriptableObject の調整値。担当はプログラマー。")
    s.heading("通常の敵（7つの見た目で10種）【決定】種類／【提案】予兆・登場")
    s.table(["モデル", "種類", "動き", "予兆", "登場", "姿（世界観）", "同じモデルの見分け方", "コードの名前", "作る時期"], [
        ("1", "単発攻撃型", "止まって狙い、1発まっすぐ撃つ", "赤い線", "1〜", "一つ目の警備ロボ", "細い銃身", "Shooter", "計画2（3週）"),
        ("1", "単発範囲型", "1発撃ち、着いた所で爆発する", "着く場所に赤い円", "11〜", "一つ目の警備ロボ", "太い砲身", "Lobber", "計画4（5週）"),
        ("2", "三発扇型", "扇形に3発を同時に撃つ", "赤い線3本", "6〜", "腕に砲が並んだ多連装ロボ", "砲が扇に開く", "SpreadShooter", "計画2（3週）"),
        ("2", "五発連射型", "同じ向きに5発を続けて撃つ", "太い赤い線", "16〜", "腕に砲が並んだ多連装ロボ", "砲が縦に並ぶ", "BurstShooter", "計画4（5週）"),
        ("3", "接触攻撃型", "プレイヤーを追ってくる、体当たり", "なし（遅い）", "2〜", "クモ型の小さな機械", "—", "Chaser", "計画1（作成中）"),
        ("3", "自爆型", "突進して自爆する", "赤い円が広がる", "7〜", "クモ型の小さな機械", "背中のコアが点滅（プログラム）", "Bomber", "計画2（3週）"),
        ("4", "地面燃焼型", "床に炎を残す。炎の上にいるとダメージ。炎は一定時間で消える", "燃える場所に薄い赤い円", "17〜", "火炎放射ロボ", "—", "Burner", "計画4（5週）"),
        ("5", "落雷型", "プレイヤーのいる場所に雷を落とす", "赤い円が縮んでから落ちる", "21〜", "浮かんでいる送電ロボ", "—", "Striker", "計画4（6週）"),
        ("6", "ハンマー回転型", "ハンマーを振り回しながら近づく", "回る範囲に赤い円", "12〜", "ハンマーアームの作業ロボ", "—", "Spinner", "計画4（5週）"),
        ("7", "時間制限型", "出てから一定の時間がたつと、プレイヤーに大きなダメージを与える攻撃を出す（ダメージは調整値）", "頭の上に ⏱ と残り秒数。最後の3秒は画面の縁が赤く点滅", "22〜", "時限装置を抱えたロボ", "—", "Countdown", "計画4（6週）"),
    ], center_cols=(1, 5))
    s.bullets([
        "同じモデルの2種は、見た目のちょっとした違い（武器の部分など）で見分ける。描く量を減らす場合は、大きさと予兆の違いだけで見分ける（工数_絵の対策1）",
        "時間制限型は 22〜（組の2回目で、時間制限型だけが出る回）にし、残り秒数を必ず見せる。時間切れは即死にせず、大きなダメージ（調整値。最初の HP の半分くらい）にする【決定】",
        "強化版の敵は、見た目を少し大きくし、色を濃くする（5色の意味の色にはしない）。色はプログラマーが出す。26〜50 の雑魚はすべて強化版（中ボス・ボスは除く）",
        "雑魚は5ウェーブで1組の2種類（A・B）を組で覚えさせる。組の表はウェーブ構成シート。22 で10種がそろい、26〜50 は組み合わせを入れ替えた2周目",
        "弾を撃つ敵（単発攻撃型・単発範囲型・三発扇型・五発連射型）は、出てから約 0.5 秒で最初の予兆を出し、何をする敵かを見せる。射程の外を歩く間も次の攻撃までの時間は進み、射程に入るとすぐ予兆を出す（秒数・射程は調整値）",
        "ふつうの敵（ボスが呼んだ雑魚、中ボスの分裂の子も含む）は、ウェーブが進むほど HP を上げる（ウェーブ1つごとに元の HP の数%、調整値）。防御力はない。中ボス・ボスには掛けず、出るたびの伸びだけにする",
        "30 からは強化がほぼそろうので、敵の HP をさらに上乗せする（ウェーブ1つごとに元の HP の 6%。30 で +6%、50 で +126%。ふつうの敵は 50 で約4.2倍。中ボス・ボスにも、出るたびの伸びのあとに掛ける。始めるウェーブと割合は調整値）【決定】",
        "2周目（26〜50）は、ふつうの敵がプレイヤーに与えるダメージ（体当たり・弾・自爆・範囲攻撃・時間切れ）も、ウェーブ1つごとに元の数%ずつ上げる（例：1.5% なら 50 で約1.4倍。始めるウェーブと割合は調整値）。中ボス・ボスには掛けない【決定】",
        "最後のボス（50）の HP は、最後に出るボスA（40。出るたびの伸びで元の2.5倍）の2倍以上にして、最後の山場にする（調整値）【決定】",
        "ウェーブが進むと、1ウェーブの敵を2〜3段階（群れ）に分けて出す（例：1〜10 は1段、11〜25 は2段、26〜 は3段。調整値）。ウェーブの並びの前から均等に分け、前の段階を倒しきるか、決めた秒数がたつかの早い方で次の段階が出る。秒数はウェーブが進むほど短くする（ウェーブ1の6秒から、ウェーブごとに同じだけ縮めて50で3秒。調整値）。全部の段階を倒したらクリア。中ボス・ボスは1段目に出て、倒した瞬間に、まだ出ていない段階は出さない（出かけの予兆も消す）。そのときに残っている敵を倒せばクリア【決定】",
    ])
    s.heading("中ボスとボス")
    s.table(["役割", "出るウェーブ", "攻撃と変化", "予兆", "", "姿（世界観）", "見た目の変化", "コードの名前", "作る時期"], [
        ("中ボス（1種）", "5・15・25・35・45", "HPが減ると分裂する。出るたびに HP と速さを上げ、分裂の数を増やす。追いかける間ごとに組の攻撃を借りるギミックをはさむ", "出る前に ⚠ が点滅", "", "金属の粒が集まった塊", "大きな塊が小さな塊に割れる（小さい塊は縮小して使う）", "Splitter", "計画3（4週）"),
        ("ボスA", "10・20・30・40", "10：突進／雑魚を呼ぶ（組の A・B を交互に）。20 から範囲攻撃を足す。30・40 は HP と速さを上げ、攻撃の間隔を短くする。自分の攻撃と、組の攻撃を借りるギミックを交互に出す", "突進は赤い線、呼ぶは赤い ! 円、範囲は赤い円", "", "大型の二足メカ", "背中のハッチが開いてクモ型を出す。範囲攻撃は「ため」の動きを使い回す（新しいコマを描かない）", "BossA", "計画3（4週）、強化版は計画4（5週）"),
        ("最後のボス", "50", "突進／弾幕（光ってから）／雑魚を呼ぶ（組の A・B を交互に）。HPが半分を切ると色と光り方が変わり、間隔が短くなる。自分の攻撃と、組の攻撃を借りるギミックを交互に出す", "光ってから撃つ、赤い ! 円", "", "ステーションの中枢機械（巨大な一つ目）", "変化はプログラマーが色と光り方で出す（変化のコマは描かない）", "FinalBoss", "計画4（6週、仮の図形）、絵は7週、調整は8週"),
    ])
    s.bullets([
        "組の攻撃を借りるギミック【決定】出し方／【提案】中身：そのウェーブの組の A の攻撃のすぐあとに B の攻撃を、ボスの位置から出す。予兆は元の雑魚と同じ赤い線・赤い円",
        "1回の攻撃は、予兆を出し終えて少し（調整値）静かになったら終わる。予兆が出ないまま長い時間（調整値）たっても終わる",
        "自爆型を借りたときは、ボスは倒れずその場で爆発する。接触攻撃型と時間制限型は攻撃を借りられないので、その雑魚をボスのまわりに呼ぶ（呼ぶ前に赤い予兆）",
        "雑魚の攻撃も見た目も増やさない。調整値は BossGimmick.asset",
    ])


SKILLS = [
    # (#, 強化, SkillId, アイコン, 見え方, 上限, 削る順, 先に作る目安)
    ("1", "HP回復", "Heal", "♥＋", "緑に光り、HPバーが戻る", "何度でも（満タンのときは候補から外す）", "", "○"),
    ("2", "最大HPアップ＋回復", "MaxHpUp", "♥↑", "HPバーが伸びる", "5", "", "○"),
    ("3", "攻撃力 +%", "AttackUp", "赤い剣＋↑", "弾が大きく光る", "5", "", "○"),
    ("4", "移動速度 +%", "MoveSpeedUp", "走る人＋↑", "走りが速くなり、残像が出る", "3", "", ""),
    ("5", "攻撃速度 +%", "AttackSpeedUp", "赤い銃＋↑", "撃つ間隔が短くなる", "5", "", "○"),
    ("6", "弾が増える：フロント", "FrontShot", "自機＋前の矢印", "前に並んで飛ぶ", "3", "", "○"),
    ("6", "弾が増える：ダイアゴナル", "DiagonalShot", "自機＋斜めの矢印", "斜め前にも飛ぶ", "2", "", "○"),
    ("6", "弾が増える：サイド", "SideShot", "自機＋左右の矢印", "画面の左右にも飛ぶ（敵の向きに関係なく、メインの弾に足す）", "1", "", "○"),
    ("6", "弾が増える：リア", "RearShot", "自機＋後ろの矢印", "画面の上下にも飛ぶ（敵の向きに関係なく、メインの弾に足す）", "1", "", "○"),
    ("6", "弾が増える：マルチショット", "MultiShot", "自機＋続く矢印", "同じ向きに続けて撃つ", "2", "4", "○"),
    ("7", "弾の性質：ウォールバウンド", "WallBounce", "壁と跳ね返る折れ線の矢印", "壁で跳ね返る", "2", "", "○"),
    ("7", "弾の性質：エネミーバウンド", "EnemyBounce", "どくろ2つと折れ線の矢印", "敵に当たると近くの別の敵へ跳ねる", "2", "4", "○"),
    ("7", "弾の性質：ピアッシング", "Pierce", "どくろを突き抜ける矢印", "敵をすり抜ける（レーザーは、取るまで最初の敵で止まり、取ると近い順に「すり抜けの数＋1」体まで貫く）", "1", "", "○"),
    ("8", "属性：炎", "Fire", "🔥（赤）", "燃えて継続ダメージの数字", "3", "", ""),
    ("8", "属性：氷", "Ice", "❄（青）", "青くなり遅くなる", "3", "", ""),
    ("8", "属性：雷", "Lightning", "⚡（白）", "白い稲妻が近くの敵へ連鎖する", "3", "", ""),
    ("8", "属性：毒【仮】", "Poison", "黄土色のしずくと泡", "継続ダメージが重なる（色は未決定）", "3", "", ""),
    ("9", "攻撃範囲 +%", "AreaUp", "◎↑", "銃は弾が大きく、レーザーは光線が太く、ランチャーは爆発が広くなる", "3", "", ""),
    ("10", "自機縮小", "Shrink", "自機＋↓", "自機が小さくなり、当たり判定も小さくなる", "2", "", ""),
    ("11", "死亡時の爆発：縦", "DeathBlastVertical", "どくろ＋赤い ↕", "倒した敵の位置から縦に爆発が広がる", "2", "4", ""),
    ("11", "死亡時の爆発：横", "DeathBlastHorizontal", "どくろ＋赤い ↔", "倒した敵の位置から横に爆発が広がる", "2", "4", ""),
    ("11", "死亡時の爆発：円", "DeathBlastRing", "どくろ＋赤い ◯", "倒した敵の位置から円の形に爆発が広がる", "2", "", ""),
    ("12", "死亡時の吸い寄せ", "DeathPull", "渦", "倒した敵の位置に、周りの敵が渦で吸い寄せられる。一度起きると数秒は起きない（クールタイム、調整値）", "2", "", ""),
    ("13", "経験値の取得率 +%", "ExpGainUp", "黄色のひし形＋↑", "拾う経験値が増え、経験値バーが速く伸びる", "3", "", ""),
    ("14", "ファンネル", "Orbiter", "自機と、周りの輪を回る小さな丸", "自機の周りを小型機が回り、敵を撃つ", "3", "", ""),
    ("15", "ネタ系【仮】", "Wildcard", "紫の杖", "【仮】（未決定シート）", "【仮】", "1", ""),
]


def build_skills(b):
    s = b.sheet("強化", "強化（15種、カード26枚）", SPEC + " §9、" + ROADMAP + "（SkillId）",
                [6, 26, 20, 16, 40, 18, 8, 10])
    s.para("【決定】種類／【提案】アイコン・見え方・重ね取り。レベルアップで選ぶのは自分を強くする強化だけ。カードには大きいアイコン＋数字＋約1秒の実演アニメを入れる。")
    s.heading("数（数式）")
    count_row = s.row
    s.table(["", "項目", "数", "", "", "", "", ""], [
        ("", "カード（SkillId）の数", None),
        ("", "先に作る目安（計画2）の数", None),
        ("", "削る順に入っているカード", None),
    ])
    s.heading("カード一覧")
    hr, first, last = s.table(
        ["#", "強化", "SkillId", "アイコンの絵", "画面での見え方", "上限（重ね取り）", "削る順", "先に作る目安"],
        [list(x) for x in SKILLS], center_cols=(1, 4, 6, 7, 8), freeze=True)
    s.ws.cell(row=count_row + 1, column=3, value="=COUNTA(C{}:C{})".format(first, last))
    s.ws.cell(row=count_row + 2, column=3, value='=COUNTIF(H{}:H{},"○")'.format(first, last))
    s.ws.cell(row=count_row + 3, column=3, value="=COUNTA(G{}:G{})".format(first, last))
    s.heading("決まり")
    s.bullets([
        "重ね取りの段階はカードに ★★ のように表示する。上限に達した強化はカード候補から外す",
        "カード3枚は重複なしでランダム。重み付けは調整値",
        "カードは縦長の UI の絵（ドット絵ではない）。上に強化のアイコン、真ん中に ★ の段階、下に実演アニメを置く【決定】縦長／【提案】中の並べ方",
        "6 と 11 のアイコンは、同じ本体の絵に「向きの印」を重ねて作り分ける",
        "アイコンは Unity Asset Store の無料の素材（Rasterloom「60 Free Game UI Icons」の白い線の絵）を元に、意味の色を塗り、同じ太さの線を足して組み立てる（tools/art/build_skill_icons.py、W8-09）。敵は灰色のどくろ、上がる／下がるは右下の矢印",
        "実演アニメは、ゲームの実際のスプライトを使ってプログラマーが作る。UI担当はカードの枠と並べ方を作る",
        "「先に作る目安」：見た目が分かりやすく、ほかの強化の土台になるもの。計画2と計画4のどちらに入れるかは計画2を書くときに決める（ロードマップ）",
        "「削る順」の数字は削る順シートの番号",
    ])


def build_screens(b):
    s = b.sheet("画面表示", "画面表示（HUD と画面の一覧）", SPEC + " §10・§6", [26, 60, 22])
    s.heading("HUD【決定】（左上にプレイヤーの情報をまとめ、フィールドを広く見せる。W8-12 で作り直し。位置は 1080×1920 の左上からの px、端の余白は 40）")
    s.table(["場所", "表示", "担当"], [
        ("プレイヤーの頭上", "HP バー（縁、暗い下地、白い帯、緑の中身）。数字は出さない。減ると緑はすぐ縮み、白い帯は約0.4秒残ってから追いかけて縮む（調整値）", "プログラマー"),
        ("左上の1段目（y 40〜96）", "コインの絵＋コイン数", "プログラマー"),
        ("左上の2段目（y 112〜168）", "★の絵＋n、その右に細い経験値バー（黄、縁つき）", "プログラマー"),
        ("左上の3段目から（y 184〜）", "選んだ武器と、取った強化の絵の一覧（80×80 のマス、左上から並べ、1段 11 個で折り返す）。マスの下地と縁は強化の分類の色（下の表）。重ね取りは ×n", "プログラマー"),
        ("右上（x 912〜1040、y 40〜168）", "⏸（押せる範囲 128×128、絵 112×112）", "プログラマー"),
        ("上の真ん中（1段目の高さ）", "段階の点（◆）。段階が2つ以上のウェーブの間だけ出す。出た段階は白、まだの段階は薄く", "プログラマー"),
        ("ウェーブの始まり", "画面の真ん中に大きく 23/50 を約1.5秒出し、薄くして消す（秒数は調整値）。51 からは分母を出さず 51 だけ。ふだんはウェーブの番号を出さない", "プログラマー"),
        ("下の真ん中（下の端から 80）", "ボス戦の間だけ、ボスの HP バー（💀付き、縁つき）", "プログラマー"),
        ("戦闘中", "ダメージ数字のポップアップ（C）、ヒットストップ・画面の揺れ（A）", "C・A"),
    ])
    s.para("下の HP バーと数字、上のウェーブの番号は出さない（HP は頭上だけ、ウェーブは始まりの大きな表示と段階の点だけ）。")
    s.heading("HUD の強化のマスの色（分類は SkillDefinition、色は UiIconVisual の調整値。下地は同じ色を薄く）")
    s.table(["分類", "強化", "色"], [
        ("回復", "回復、最大 HP", "緑"),
        ("強さ", "攻撃力、攻撃速度、移動速度、攻撃範囲、自機縮小、経験値の取得率", "灰"),
        ("弾の数", "前・斜め・横・後ろ、連射", "橙"),
        ("弾の性質", "壁で跳ね返る、敵で跳ね返る、貫通", "桃"),
        ("属性", "炎、氷、雷、毒", "茶"),
        ("追加の攻撃", "ファンネル、敵の死亡時に爆発（3つ）、吸い寄せ", "白"),
        ("特別", "ネタ系", "紫（レア）"),
        ("武器のマス", "—", "暗い灰の下地と白い縁"),
    ])
    s.heading("画面の一覧")
    s.table(["画面", "並べるもの", "担当"], [
        ("ホーム", "▶、最高記録 37/50、⏱ 最短タイム、∞ と最高のウェーブ（51 から先へ進んだことがあれば）", "プログラマー"),
        ("ホームの武器と実演", "武器3種の絵（縦長のカード）、選んだ武器の印、攻撃の実演の枠（プレイヤーと的の敵と弾は戦いの絵を使う）", "プログラマー"),
        ("カード選択", "カード3枚（アイコン2倍、★の段階、実演アニメ）。クリックか 1 2 3", "プログラマー"),
        ("一時停止", "▶ ↻ 🏠 ⚙", "プログラマー"),
        ("設定", "⚙、♪ と 🔊 の2行（− 10本の棒 ＋、0 で消音の絵）、←", "プログラマー"),
        ("ランキング", "🏆、上位10行（🥇🥈🥉／順位、🏆 ⏱ 時間か ∞ n ⏱ 時間か 23/50、武器）、統計 ▶ 🏆 💀 ⏱、🏠", "プログラマー"),
        ("クリア", "🏆（後ろに一枚絵。届くまでは 🏆 だけ）、⏱、コイン、∞ と到達ウェーブ（51 から先へ進んだとき）、↻ 🏠", "プログラマー"),
        ("死亡", "💀、23/50、武器と強化のアイコン、↻ 🏠", "プログラマー"),
    ])
    s.para("大まかな配置は「画面構成」シートの図を見る。仕上げのレイアウト（縦長）の絵はスキル系UI担当が4週目までに作る。開発ビルドやデバッグ表示でも文字を出さない。")


def build_layouts(b):
    """画面ごとの配置の目安。縦長 270×480 を 1マス＝10px の箱と円で描く。"""
    W, H, GAP = 27, 48, 2
    s = b.sheet("画面構成", "画面構成（配置の目安・縦長 270×480）", SPEC + " §6・§10", [1.0] * (4 * W + 3 * GAP))
    ws = s.ws
    BG, HUD, DIM, PANEL = "3A3F47", "1E2126", "2A2D33", "2B2F36"
    WALL, OBST, BTN, ICON, CARD, PICTURE = "6B6F76", "8A8F98", "D6D6D6", "BDBDBD", "EEEEEE", "4A5059"
    WHITE, GREEN, YELLOW, RED, RED_AREA = "FFFFFF", "43A047", "FDD835", "E53935", "E57373"
    ENEMY_GRAY, ENEMY_BROWN, ENEMY_PINK, XP_EMPTY = "9E9E9E", "8D6E63", "F48FB1", "555A62"
    MIDDLE = Alignment(horizontal="center", vertical="center", wrap_text=True)
    LINE = Side(style="thin", color=HUD)
    FRAME = Side(style="medium", color="000000")

    s.heading("この図の見方")
    s.bullets([
        "縦長の画面（270×480。P2-00 で切り替えたあと）の配置の目安。1マス＝10px。キャラの絵（32×32）はおよそ3×3マス。カード、アイコン、ボタンはドット絵ではない普通の2Dの絵。",
        "箱と円は場所と大きさの目安で、絵ではない。仕上げのレイアウトの絵はスキル系UI担当が4週目までに作る。",
        "画面の中に出すのは記号と数字だけ。①②③や図の下の説明は仕様書のためのもので、ゲームには出さない。",
        "色は「色の目安」を見る。青と紫は意味のある物だけに使うので、この図では使っていない。",
    ])

    class Mock:
        def __init__(self, slot, top, name):
            self.r0, self.c0 = top, 1 + slot * (W + GAP)
            ws.merge_cells(start_row=top - 1, start_column=self.c0, end_row=top - 1, end_column=self.c0 + W - 1)
            c = ws.cell(row=top - 1, column=self.c0, value=name)
            c.font = font(True, 10, C_TITLE)

        def at(self, x, y):
            return ws.cell(row=self.r0 + y, column=self.c0 + x)

        def screen(self):
            for y in range(H):
                for x in range(W):
                    c = self.at(x, y)
                    c.fill = fill(BG)
                    c.border = Border(left=FRAME if x == 0 else None, right=FRAME if x == W - 1 else None,
                                      top=FRAME if y == 0 else None, bottom=FRAME if y == H - 1 else None)

        def paint(self, x, y, w, h, color):
            for yy in range(y, y + h):
                for xx in range(x, x + w):
                    self.at(xx, yy).fill = fill(color)

        def circle(self, cx, cy, r, color, label=None, label_color="000000"):
            for y in range(int(cy - r) - 1, int(cy + r) + 2):
                for x in range(int(cx - r) - 1, int(cx + r) + 2):
                    if (x - cx) ** 2 + (y - cy) ** 2 <= r * r:
                        self.at(x, y).fill = fill(color)
            if label:
                self.text(cx, cy, label, label_color)

        def text(self, x, y, label, color, size=8):
            c = self.at(x, y)
            c.value = label
            c.font = font(True, size, color)
            c.alignment = MIDDLE

        def box(self, x, y, w, h, color, label="", size=9, label_color="000000", border=True):
            c = self.at(x, y)
            c.value = label or None
            c.fill = fill(color)
            c.font = font(True, size, label_color)
            c.alignment = MIDDLE
            if border:
                c.border = Border(left=LINE, right=LINE, top=LINE, bottom=LINE)
            if w > 1 or h > 1:
                ws.merge_cells(start_row=self.r0 + y, start_column=self.c0 + x,
                               end_row=self.r0 + y + h - 1, end_column=self.c0 + x + w - 1)

    def home(m):
        m.box(1, 0, 3, 2, BTN, "🏆", 9)
        m.box(23, 0, 3, 2, BTN, "⚙", 9)
        # 実演の枠：戦いの画面を縦長のまま縮めたもの（壁と床、下にプレイヤー、上に的の敵）
        m.paint(6, 2, 15, 26, WALL)
        m.paint(7, 6, 13, 21, BG)
        m.paint(14, 9, 2, 2, ENEMY_GRAY)
        m.paint(14, 14, 1, 1, WHITE)
        m.paint(13, 18, 1, 1, WHITE)
        m.paint(11, 22, 2, 2, WHITE)
        for x, label in ((4, "①"), (11, "②"), (18, "③")):
            m.paint(x, 29, 5, 7, CARD)
            m.box(x + 1, 30, 3, 3, ICON, label, 10)
        m.box(11, 28, 5, 1, BG, "▼", 8, WHITE, False)
        m.box(11, 38, 5, 5, BTN, "▶", 16)
        m.box(6, 44, 15, 2, PANEL, "37/50", 10, WHITE, False)

    def play(m):
        m.paint(0, 0, W, 4, BG)
        m.paint(0, 4, W, 1, WALL)
        m.paint(0, 4, 1, H - 4, WALL)
        m.paint(W - 1, 4, 1, H - 4, WALL)
        m.paint(0, H - 1, W, 1, WALL)
        m.box(1, 1, 6, 1, BG, "● 120", 8, YELLOW, False)
        m.box(11, 1, 5, 1, BG, "◆◆◇", 7, WHITE, False)
        m.box(23, 1, 3, 3, BTN, "⏸", 10)
        m.box(1, 3, 3, 1, BG, "★5", 8, WHITE, False)
        m.paint(5, 3, 10, 1, YELLOW)
        m.paint(15, 3, 7, 1, XP_EMPTY)
        m.box(1, 5, 2, 2, ICON, "◆", 7)
        for x in (3, 5, 7, 9):
            m.box(x, 5, 2, 2, ICON, "◇", 7)
        m.paint(5, 30, 3, 2, OBST)
        m.paint(18, 18, 2, 3, OBST)
        m.circle(6, 13, 1.6, ENEMY_GRAY)
        m.circle(9, 21, 1.6, ENEMY_PINK)
        m.circle(20, 25, 1.6, ENEMY_BROWN)
        m.text(8, 11, "12", WHITE)
        m.paint(10, 30, 1, 1, WHITE)
        m.paint(9, 26, 1, 1, WHITE)
        m.paint(12, 33, 2, 1, GREEN)
        m.paint(14, 33, 1, 1, WHITE)
        m.circle(13, 36, 1.6, WHITE)
        m.circle(19, 40, 3, RED_AREA, "!", "000000")
        m.paint(3, 44, 10, 1, RED)

    def cards(m):
        m.paint(0, 0, W, H, DIM)
        for i, x in enumerate((1, 10, 19)):
            m.paint(x, 14, 8, 13, CARD)
            m.box(x + 2, 15, 4, 4, ICON, "①", 11)
            m.box(x + 1, 19, 6, 1, CARD, "★★", 8, "000000", False)
            m.box(x + 1, 21, 6, 5, BG, "③", 10, WHITE)
            m.box(x + 2, 29, 4, 3, BTN, str(i + 1), 11)

    def pause(m):
        m.paint(0, 0, W, H, DIM)
        m.box(8, 12, 11, 4, BTN, "▶", 16)
        m.box(8, 18, 11, 4, BTN, "↻", 16)
        m.box(8, 24, 11, 4, BTN, "🏠", 14)
        m.box(12, 30, 3, 3, DIM, "⚙", 12, WHITE, False)

    def clear(m):
        m.box(2, 4, 23, 15, PICTURE, "🏆", 28, WHITE)
        m.box(6, 22, 15, 3, PANEL, "⏱ 12:34", 11, WHITE, False)
        m.box(6, 26, 15, 3, PANEL, "● 120", 11, YELLOW, False)
        m.box(5, 33, 7, 5, BTN, "↻", 16)
        m.box(15, 33, 7, 5, BTN, "🏠", 14)

    def death(m):
        m.box(9, 4, 9, 8, PANEL, "💀", 26, WHITE, False)
        m.box(6, 14, 15, 3, PANEL, "23/50", 11, WHITE, False)
        m.box(3, 19, 3, 3, ICON, "◆", 8)
        for x, y in ((7, 19), (11, 19), (15, 19), (19, 19), (3, 23), (7, 23)):
            m.box(x, y, 3, 3, ICON, "◇", 8)
        m.box(5, 33, 7, 5, BTN, "↻", 16)
        m.box(15, 33, 7, 5, BTN, "🏠", 14)

    bands = [
        [("ホーム", home, "上の枠＝選んだ武器の攻撃の実演（ループ）。戦いの画面を縦長のまま縮めたもの（同じ床と壁、下にプレイヤー、上に的の敵）\n①②③＝武器3種の縦長のカード。▼＝選んだ武器（開いたときは前回の武器）\n▶＝選んだ武器で開始　37/50＝最高記録（クリア済みなら ⏱ 最短タイム）\n左上 🏆＝ランキング　右上 ⚙＝設定"),
         ("プレイ（HUD）", play, "左上の1段目：●＝コイン。上の真ん中：◆＝段階の点（段階が2つ以上のウェーブだけ）。右上：⏸\n左上の2段目：★5＋細い経験値バー（黄、縁つき）\n3段目から：◆武器、◇強化（80×80 のマス、分類の色の下地と縁。収まらなければ折り返す）\nボス戦では下の真ん中に赤いボスのHPバー＋💀。ウェーブの番号は始まりに真ん中へ大きく出すだけ\n白＝プレイヤー（頭上に緑のHPバーと白い帯。数字は出さない）、白い点＝弾、灰・桃・茶＝敵、12＝ダメージ数字\n赤い円と赤い線＝攻撃の予兆"),
         ("カード選択", cards, "画面を暗くして縦長のカード3枚を並べる\n①強化のアイコン　★★＝段階\n③実演アニメ（ゲームのスプライト）\n1 2 3＝キーでも選べる（クリックでも可）")],
        [("一時停止", pause, "▶続ける　↻やり直し　🏠ホーム\n⚙＝設定（音量の画面を重ねて開く）"),
         ("クリア", clear, "🏆の後ろに一枚絵（届くまでは🏆だけ）\n⏱＝クリアまでの時間　●＝得たコイン\n↻やり直し　🏠ホーム"),
         ("死亡", death, "💀と、たどり着いたウェーブ 23/50\n◆武器と◇取った強化のアイコン\n↻やり直し　🏠ホーム")],
    ]
    legend = [(WALL, "壁"), (OBST, "障害物"), (BTN, "ボタン（中立の色）"),
              (ICON, "アイコンの場所（中身は絵）"), (CARD, "カード（縦長）"), (PICTURE, "一枚絵の場所"), (WHITE, "プレイヤー・弾"),
              (ENEMY_GRAY, "敵（灰）"), (ENEMY_PINK, "敵（桃）"), (ENEMY_BROWN, "敵（茶）"),
              (RED, "攻撃の予兆（赤い線）"), (RED_AREA, "攻撃の予兆（赤い円）"), (GREEN, "HP"),
              (YELLOW, "経験値・コイン")]

    top = s.row + 2
    for band_no, band in enumerate(bands):
        for y in range(H):
            ws.row_dimensions[top + y].height = 9
        cap_row = top + H + 1
        cap_lines = 1
        for slot, (name, draw, caption) in enumerate(band):
            m = Mock(slot, top, name)
            m.screen()
            draw(m)
            ws.merge_cells(start_row=cap_row, start_column=m.c0, end_row=cap_row, end_column=m.c0 + W - 1)
            c = ws.cell(row=cap_row, column=m.c0, value=caption)
            c.font = font(size=8)
            c.alignment = WRAP
            cap_lines = max(cap_lines, lines_needed(caption, 34))
        if band_no == len(bands) - 1:
            m = Mock(len(band), top, "色の目安")
            for i, (color, label) in enumerate(legend):
                y = 1 + i * 3
                m.box(1, y, 3, 2, color)
                ws.merge_cells(start_row=top + y, start_column=m.c0 + 5, end_row=top + y + 1, end_column=m.c0 + W - 1)
                c = m.at(5, y)
                c.value = label
                c.font = font(size=9)
                c.alignment = Alignment(vertical="center")
        ws.row_dimensions[cap_row].height = 12 * cap_lines
        top = cap_row + 3
    s.row = top


def build_art(b):
    s = b.sheet("絵の方針", "絵の方針（ドット絵はキャラだけ）【提案】", SPEC + " §11、" + WORLD + " §6", [26, 66, 18])
    s.para("ドット絵で描くのはキャラクターだけ。カード、アイコン、ボタン、ピクトグラム、操作案内の絵は、普通の2Dの UI の絵で描く【決定】。")
    s.para("細かい見た目（線の有無、色の数、陰影、頭身）はデザイナーが決める。工数は下の大きさを前提に見積もっているので、大きさを変えるときは工数も見直す。")
    s.table(["項目", "前提", ""], [
        ("描画の基準解像度", "270×480（1080×1920 の 4倍拡大）。URP 2D の Pixel Perfect Camera を使う（フィールドとキャラ）。UI は別に、Canvas Scaler（基準 1080×1920）でなめらかに描く", ""),
        ("フィールド", "1画面＝270×480 の中に収める（壁を含む）。HUD はフィールドの上に重ねる。戦える広さはおよそ 240×400", ""),
        ("タイル", "16px のマス目（1ユニット＝16px、PPU 16）。フリー素材もこの大きさのものを選ぶ", ""),
        ("ドット絵にするもの", "キャラクターだけ（プレイヤー、敵、中ボス、ボス）。すべて 32×32 で描く。32×32 は 2×2 ユニット", "【決定】"),
        ("中ボス・ボス", "32×32 で描き、ゲーム内で 2倍に拡大して表示する（倍率は調整値）", ""),
        ("フリー素材", "タイル、障害物、エフェクトはドット絵のフリー素材を使う（大きさは 32×32 に縛らない）", ""),
        ("UI の絵", "カード、カードの枠、強化と武器のアイコン、ボタン、HUD のピクトグラム、操作案内の絵はドット絵にしない。普通の2Dの絵（なめらかな線）で描き、大きさも 32×32 に縛らない", "【決定】"),
        ("カード", "縦長（縦横の比は 3:2 くらい）。枠は伸ばしても崩れないよう 9スライスで描く", "【決定】縦長／【提案】比と描き方"),
        ("強化・武器のアイコン", "UI の絵。256×256 くらいで描き、カードや HUD では縮めて使う", ""),
        ("HUD のピクトグラム・ボタン", "UI の絵。128×128 くらいで描き、縮めて使う", ""),
        ("向き", "左右だけ（右向きを描き、左は反転）。上下の向きは描かない", ""),
        ("被弾の白い光り", "プログラマーがシェーダーで出す（コマを描かない）", ""),
        ("強化版の色", "プログラマーが色を変えて出す（別の絵を描かない）", ""),
        ("取り込み", "キャラとフリー素材：Filter Mode は Point、圧縮なし（PixelArtImportPostprocessor が自動で設定する）。UI の絵：Filter Mode は Bilinear（Point にしない）", ""),
    ])
    s.heading("受け渡しと素材")
    s.bullets([
        "UI の絵は1枚ずつの PNG（背景は透明）で渡す",
        "キャラの絵は PNG のスプライトシート（コマを横一列、1コマの大きさをそろえる）で渡す。Unity への取り込みはプログラマーが行う",
        "プログラマーは、仮の絵（円や四角）を入れた「見た目の表」（Data/Visuals/ の ScriptableObject）で作る。絵が届いたら、表の枠に絵をアタッチするだけで差し替わる（V-01）",
        "キャラのアニメは Animator Controller を使わず、表に並べたコマを Tick で切り替えて出す。左向きは反転",
        "全員の素材について、間に合わない場合の代わり（仮の図形、既存の絵の流用）を先に決めておく",
        "背景とエフェクトはフリー素材。キャラの絵柄と合うかを1週目に確かめる。合わない場合は素材側の色をプログラマーが合わせる",
        "フリー素材は、表記（クレジット）の要らないもの（CC0、OFL のフォントなど）だけを使う。クレジットは作らないので、CC-BY など表記が要る素材は使わない。素材を買う予算は無い。Unity Asset Store の無料の素材で表記の要らないものは使ってよいが、素材のファイルそのものはリポジトリに入れない（組み立てた絵だけを入れる。W8-09）",
        "SF の素材には文字が入りやすい（画面の表示、警告の看板、機体の番号など）。取り込む前に確認して消す。docs/assets-list.md に記録する",
    ])
    s.heading("フリー素材（担当：プログラマー、約3人日。仮アイコンの 0.5 を含む）")
    s.table(["素材", "探すもの", ""], [
        ("床と壁", "金属の床と壁のタイル（ドット絵、16px）", ""),
        ("障害物", "コンテナ、柱、機械の箱（6パターンを組めるだけの種類）", ""),
        ("エフェクト", "命中、爆発、炎、冷却ガス、稲妻、回復、レベルアップの光", ""),
        ("弾", "光弾、光線、敵の弾（見つからなければプログラマーが図形で作る）", ""),
        ("仮アイコン", "強化と武器の仮アイコン（UI担当の絵が届くまで使う）", ""),
        ("音", "効果音、BGM（10ウェーブごとに変えられるなら変える）", ""),
        ("フォント", "数字と記号が入った、読みやすいフォント（ピクセルフォントでなくてよい）", ""),
    ])
    s.para("候補：Kenney、OpenGameArt（CC0 で絞り込む）。中身とライセンスは取り込む前に確認する。")


def build_world(b):
    s = b.sheet("世界観", "世界観（SF・確定版）", WORLD + " §1〜§3", [22, 56, 40])
    s.para("ネオンの街の地下にある、乗っ取られたロボット工場で、パワースーツの兵士が暴走したロボットの波を50回しのぎ切る。", bold=True)
    s.para("50回しのぎ切ったあとも波は止まらない。倒れるまで 51 から先へ戦い続け、どこまで進めたかを競う（エンドレス）【決定】")
    s.heading("フィールド")
    s.bullets([
        "ネオンの街の地下にある、乗っ取られたロボット工場。1画面の縦長 270×480 の中に壁まで収める【決定】縦長／【提案】ロボット工場",
        "床は灰色の金属の板、壁は工場の機械。床の縁と障害物の上の縁に青緑のネオンの細い線【提案】",
        "障害物（コンテナ、柱、機械の箱）の並びを6パターン用意し、ウェーブごとに切り替える。パターンはプログラマーが組む",
        "色合いの変化はプログラマーが照明と色調で出す。照明は画面全体の1つだけで、部分的な明かりは出さない。ネオンは絵に描いた青緑の細い線だけ",
    ])
    s.heading("照明（10ウェーブごと）")
    s.table(["ウェーブ", "照明", "注意"], [
        ("1〜10", "通常の白い照明", "色合いは彩度を抑え、色の意味の5色に見えないようにする"),
        ("11〜20", "薄暗い照明", ""),
        ("21〜30", "暗い紺色の照明", ""),
        ("31〜40", "照明がゆっくり明滅する", ""),
        ("41〜50", "地上から差し込む街の淡い光", "警報灯のような赤い照明は使わない。51 から先（エンドレス）もこの照明のまま"),
    ])
    s.heading("プレイヤーと武器")
    s.table(["役割", "姿", "ひと目で分かる理由"], [
        ("プレイヤー", "パワースーツを着た兵士【決定】。選んだ武器を両手で構える", "武器を構える姿で「撃つ人」と分かる。武器の形で今どの武器か分かる"),
        ("銃", "小型の光線銃", "白い光弾"),
        ("レーザー", "長い銃身", "一瞬だけ伸びる白い光線"),
        ("ランチャー", "太い筒", "小さな弾が飛び、当たると白っぽい爆発"),
    ])
    s.para("敵とボスの姿は「敵とボス」シートにまとめた。")


def build_tech(b):
    s = b.sheet("技術方針", "技術方針【提案】", SPEC + " §12、CLAUDE.md、" + ROADMAP, [24, 70, 18])
    s.table(["項目", "方針", ""], [
        ("エンジン", "Unity 6000.5.10f1。URP 2D Renderer のテンプレート", ""),
        ("ドット絵", "Pixel Perfect Camera（基準 270×480、Orthographic Size 15、Crop Frame は Windowbox）。キャラとフリー素材の画像は Filter Mode を Point、圧縮なし", ""),
        ("UI", "uGUI の Canvas（Screen Space - Overlay）。Canvas Scaler は Scale With Screen Size、基準 1080×1920。UI の画像は Filter Mode を Bilinear。のちの iPad・iPhone に備えて、画面の端を基準に置き、端に余白をとる", ""),
        ("画面", "Player Settings で縦長のウィンドウ（540×960）。全画面では整数倍で拡大し、左右は黒い帯", ""),
        ("入力", "Input System。キーボードとマウスのドラッグを同じ「移動ベクトル」に変換する", ""),
        ("データ", "武器・強化・敵・ウェーブ・障害物のパターンは ScriptableObject。データを足すだけで増やせるようにする。数値はコードに直接書かない", ""),
        ("文字", "TextMeshPro、数字と記号だけのフォントのアセット（UI の絵に合う読みやすいフォント）", ""),
        ("見た目の表", "絵は数値と分けて「見た目の表」（Data/Visuals/ の ScriptableObject）に置く。キャラ（CharacterVisual：待機・移動・攻撃・やられのコマ、fps、大きさ、足元の位置。プレイヤーは武器ごとに3つ、敵は EnemyDefinition の _visual から指す）、弾、フィールド（床・壁、10ウェーブごとの照明5段、飾り）、障害物、エフェクト、UI のアイコン、音。最初は仮の絵を入れておき、絵が届いたら枠にアタッチするだけにする。空の枠がないことと、まだ仮の絵の枠の一覧を EditMode テストで確かめる（V-01）", ""),
        ("つなぎ目の約束", "プレイヤー・敵・進行と UI の作る物がつながる所を、作り始める前に決めて型だけ先に入れる（P1-11。4週目に3人で決めた）：狙う相手を返す口、ダメージと死亡のイベント（経験値とコインの量を含む）、HUD が読むプレイヤーの状態、状態異常（火・氷・毒）を受ける口、近くの敵を探す問い合わせ（EnemyRegistry）、GameClock の一時停止とヒットストップ", ""),
        ("シーン", "Root Scene 方式。Root.unity（Main・RootScene・カメラ・EventSystem）は消えず、その上に Title／Home／Battle／Result を加算で読み込んで入れ替え、Pause・Ranking・Settings を重ねる。武器を選ぶ並びと攻撃の実演は Home の画面の中。Battle はフィールド1つで、ウェーブはデータを順に読んで敵と障害物を出す。Result は 🏠 で Home、↻ で Battle。ビルドもエディタの ▶ も Root から始まる（Scenes/Sandbox のシーンだけは開いたシーンのまま）", ""),
        ("カメラ", "Prefabs/System/MainCamera.prefab の位置は (0, 0, -10) から動かさない。カメラは動かない", ""),
        ("共同作業", "シーンを同時に2つのセッション（ワークツリー）で編集しない。Root・Title・Home・Battle・Result・Pause・Ranking・Settings の .unity を触るタスクは1つずつ進める。部品の試しはプレハブと Scenes/Sandbox/Sandbox_<名前>.unity。UnityYAMLMerge を各自設定する", ""),
        ("ビルド", "Windows と Mac のスタンドアロン", ""),
        ("テスト", "純粋なロジック（ダメージ計算、強化の重ね取り、カードの抽選、ウェーブの進行、障害物のパターンの選び方）は EditMode テスト", ""),
    ])
    s.heading("アセンブリとフォルダ")
    s.table(["アセンブリ", "置き場所と中身", "名前空間"], [
        ("PictoArcher.Core", "Assets/_Project/Scripts/Core。純粋な C#（MonoBehaviour と UnityEngine の部品を使わない）。テストの対象", "PictoArcher.Core"),
        ("PictoArcher.Game", "Assets/_Project/Scripts/Game。MonoBehaviour と ScriptableObject", "PictoArcher.Game"),
        ("PictoArcher.Editor", "Assets/_Project/Scripts/Editor。エディタ専用", "PictoArcher.Editor"),
        ("PictoArcher.Tests.EditMode", "Assets/_Project/Tests/EditMode/<クラス名>Tests.cs。NUnit", "PictoArcher.Tests.EditMode"),
    ])
    s.heading("レイヤー")
    s.table(["番号", "名前", "使う物"], [
        ("6", "Player", "プレイヤー"),
        ("7", "Enemy", "敵"),
        ("8", "PlayerShot", "プレイヤーの弾（Projectile）"),
        ("9", "Wall", "壁と障害物"),
    ], center_cols=(1,))
    s.heading("コードの名前（役割で付ける）")
    s.table(["役割", "コードの名前", ""], [
        ("プレイヤーの弾", "Projectile（レイヤー PlayerShot）", ""),
        ("武器（銃／レーザー／ランチャー）", "WeaponId.Shot／WeaponId.Beam／WeaponId.Blast", ""),
        ("接触攻撃型／単発攻撃型／単発範囲型", "Chaser／Shooter／Lobber", ""),
        ("三発扇型／五発連射型／自爆型", "SpreadShooter／BurstShooter／Bomber", ""),
        ("地面燃焼型／落雷型／ハンマー回転型／時間制限型", "Burner／Striker／Spinner／Countdown", ""),
        ("中ボス／ボスA／最後のボス", "Splitter／BossA／FinalBoss", ""),
        ("障害物のパターン", "ObstacleLayout（ScriptableObject。WaveDefinition から指定する）", ""),
        ("強化", "SkillId（強化シートの26枚）", ""),
    ])


def build_roles(b):
    s = b.sheet("分担", "分担", SPEC + " §13、" + WORLD + " §4・§5・§7", [20, 10, 64, 22])
    s.table(["担当", "名前", "作るもの", "工数"], [
        ("Aさん（プログラマー。5週目まで）", "肴場", "プレイヤー：操作、射撃、武器3種、弾と当たり判定、障害物との当たり、強化の仕組みと26枚の効果、経験値とコイン、手触り（ヒットストップ、揺れ）、プレイヤーのアニメの組み込み", "20.75人日（工数_プログラマー）"),
        ("Bさん（プログラマー。5週目まで）", "洞", "敵：敵AI 10種、中ボス1種、ボス2種、予兆、出現、仮の敵の定義13種、被弾の光りと強化版の色、敵のアニメの組み込み、プログラムで出す敵の動き", "21人日"),
        ("Cさん（プログラマー。6週目からは A・B の区分も）", "山田", "進行とUI：見た目の表の土台、つなぎ目の約束のとりまとめ、ウェーブの進行と50ウェーブの構成、障害物のパターン、ホームと武器を選ぶ画面、カード選択、カードの実演アニメ、HUD とダメージ数字、結果画面、チュートリアル、音、保存、照明の変化、フリー素材と素材一覧、仮アイコン、文字ゼロのルール管理、CLAUDE.md、この仕様書", "24人日"),
        ("キャラ担当", "吾郷", "パワースーツの兵士（武器3種）、通常の敵（7つの見た目で10種）、中ボス1種、ボス2種", "対策なし28人日／対策をして22人日（工数_絵）"),
        ("スキル系UI担当", "村上", "強化のアイコン15種（26枚分）、武器のアイコン3種、カードの枠、HUD とボタンのピクトグラム、操作案内の絵、画面のレイアウト、フォントの記号の描き足し", "対策なし26人日／対策をして約23.5人日"),
        ("デザイナー（補助）", "小林", "背景の飾り小物（フリー素材の不足分を補う）、宣伝用のキービジュアル（ゲームの外で使う。文字なし）、クリア画面の一枚絵", "届いた時点で差し込む"),
    ])
    s.bullets([
        "6週目から、A・B・C の作業はすべて山田が受け持つ（設計書 §13「6週目からの見直し」）。A・B・C は作業の区分（プレイヤー／敵／進行と UI）として残す。工数の列は4週目の見直しの時点の見積もり",
        "前の版で A さんが担当していた「カードの実演アニメ」「ダメージ数字」「照明の変化」は C（進行と UI）の区分に移した",
        "プログラマーは、仮の絵を入れた見た目の表で作り、絵が届いたら表にアタッチするだけで差し替える（V-01）",
        "Battle は見た目の表を読む形で一度つないでおく。プレイヤーと敵は、アセット（定義と表）を足すだけで出せる",
        "デザイナー（補助）の作業は、ほかの担当の作業を待たずに始められ、ほかの担当もこの作業を待たない",
        "絵の順番は、プログラムで使い始める順に合わせてデザイナーが入れ替えてよい",
    ])


PROG_WORK = {
    "A": [
        ("移動と射撃", 2, "計画1・2"),
        ("武器3種（銃、レーザー、ランチャー）", 2.5, "計画2"),
        ("弾の管理・当たり判定・障害物との当たり", 1, "計画1・2"),
        ("強化の仕組み（カード、重ね取り、抽選）", 2, "計画2"),
        ("強化26枚の効果（ネタ系は中身が決まっていないので抽選に出さない）", 10.5, "計画2・4"),
        ("手触り（ヒットストップ、揺れ）", 2, "計画5"),
        ("経験値とコインの落下と吸い寄せ", 0.5, "計画2"),
        ("プレイヤーのアニメの組み込み（武器3種。見た目の表にアタッチするだけ）", 0.25, "計画2〜5"),
    ],
    "B": [
        ("敵の土台と予兆と出現", 2, "計画1・2"),
        ("通常の敵10種", 8, "計画1・2・4"),
        ("中ボス", 1.5, "計画3"),
        ("ボス2種（ボスAの強化版の範囲攻撃と、最後のボスが雑魚を呼ぶのを含む）", 5, "計画3・4"),
        ("仮の敵の定義13種（P2-10）", 0.5, "計画2"),
        ("被弾の白い光りと強化版の色", 1, "計画4"),
        ("敵のアニメの組み込み（見た目の表にアタッチするだけ）", 1, "計画2〜5"),
        ("プログラムで出す動き（揺れ、回転、点滅）", 1, "計画4"),
        ("ボスの動きの調整", 1, "計画4・8週"),
    ],
    "C": [
        ("土台・文字ゼロの仕組み・CLAUDE.md（計画1で済み）", 1.5, "計画1"),
        ("縦長への切り替え（計画1の直し）", 0.5, "計画2"),
        ("見た目の表の土台（V-01）", 1, "計画1"),
        ("つなぎ目の約束（P1-11）", 0.5, "計画1"),
        ("ウェーブの進行", 1, "計画1"),
        ("50ウェーブの構成", 2, "計画3"),
        ("障害物のパターンと切り替え", 1.5, "計画3"),
        ("HUD", 1.5, "計画1〜3"),
        ("カード選択の画面", 1, "計画2"),
        ("武器を選ぶ画面", 0.5, "計画3"),
        ("ホーム・結果・死亡の画面", 1, "計画3"),
        ("保存", 0.5, "計画3"),
        ("一時停止", 0.5, "計画3"),
        ("チュートリアル", 2, "計画4"),
        ("音", 1, "計画5"),
        ("フリー素材の取り込み", 2.5, "1〜7週"),
        ("仮アイコン（フリー素材で用意）", 0.5, "計画2"),
        ("カードの実演アニメ", 3, "計画4"),
        ("ダメージ数字", 0.5, "計画2"),
        ("照明の変化", 0.5, "計画4"),
        ("ビルド（縦長のウィンドウ）", 1, "8週"),
    ],
}

PLAN1_TASKS = [
    ("1 土台と CLAUDE.md", "C", "1（初日）", "なし", 0.75),
    ("2 データ形式と共通部品", "A", "1", "1", 0.5),
    ("3 文字ゼロとドット絵の取り込み", "C", "1", "1", 0.75),
    ("4 移動ベクトル", "A", "1", "1", 0.5),
    ("5 照準と連射", "A", "1", "1", 0.5),
    ("6 HPと無敵時間", "B", "1", "1", 0.5),
    ("7 ウェーブの進行", "C", "1", "1", 1),
    ("8 プレイヤーと弾", "A", "1–2", "2, 3, 4, 5, 6", 1.5),
    ("9 追う敵と出現予兆", "B", "1–2", "2, 3, 6", 2.25),
    ("10 フィールド・ウェーブの流れ・HUD", "C", "2", "3, 7, 8, 9", 1.5),
]


def build_prog_effort(b):
    s = b.sheet("工数_プログラマー", "プログラマーの工数（5週目までは3人で各 24人日。6週目からは1人で 15人日）", SPEC + " §13、docs/superpowers/plans/2026-10-26-plan1-core-loop.md",
                [10, 46, 13, 13, 11, 14, 30], has_inputs=True)
    s.heading("6週目からの見直し（2026-11-28）：プログラマー1人")
    s.para("6週目からプログラマーは山田の1人で、A・B・C の作業をすべて受け持つ。仕様は変えず、削らない。作業日は週5日。残りの見積もりは作業工程シートから数式で数える（担当が「プログラマー」で、状態が「済み」でないタスク）。見積もりは設計書のまま（Claude を使う前提）にし、毎週の終わりに実績と比べて見直す。")
    solo_row = s.row
    s.table(["", "項目", "人日", "", "", "", "メモ"], [
        ("", "6〜8週目に使える作業日", 15, "", "", "", "週5日×3週（設計書 §3）"),
        ("", "残りの見積もり", None, "", "", "", "作業工程シートの数式"),
        ("", "使える日−残りの見積もり", None, "", "", "", "マイナスは、はみ出す日数"),
    ], formats={3: "0.0#"})
    # 書き込むのは使える作業日だけ。残りの2行は数式なので引き継がない
    s.ws.cell(row=solo_row + 1, column=3).fill = fill(C_INPUT)
    b.input_cells = getattr(b, "input_cells", []) + [
        ("工数_プログラマー", "C{}".format(solo_row + 1), "B{}".format(solo_row + 1))]
    s.ws.cell(row=solo_row + 2, column=3,
              value="=SUMIFS('作業工程'!H:H,'作業工程'!D:D,\"プログラマー\",'作業工程'!I:I,\"<>済み\")").number_format = "0.0#"
    s.ws.cell(row=solo_row + 3, column=3, value="=C{}-C{}".format(solo_row + 1, solo_row + 2)).number_format = "+0.0#;-0.0#;0"

    s.heading("4週目の見直しの時点（3人のころ）")
    s.para("見積もりは「Claude を使うとコードを書く作業が約半分になり、全体で3〜4割少なくなる」という推測にもとづく。2週目の終わりに実績と比べて見直す。速くならなかった場合は3人とも 32〜35人日になり、約10日はみ出す。そのときは削る順シートを当てはめる。")
    s.heading("使える日数（調整値。3人のころ）")
    cap_row = s.row
    s.table(["", "項目", "人日", "", "", "", "メモ"], [
        ("", "1人が使える作業日", 24, "", "", "", "週3日×8週（設計書 §3）"),
    ], input_cols=(3,))
    cap = "$C${}".format(cap_row + 1)

    s.heading("担当ごとの見積もりと実績")
    summary = []
    for who, items in PROG_WORK.items():
        rows = [[who, name, est, None, None, plan, ""] for name, est, plan in items]
        hr, first, last = s.table(["担当", "作業", "見積もり（人日）", "実績（人日）", "差", "計画", "メモ"],
                                  rows, input_cols=(4,), center_cols=(1, 3, 4, 5, 6), key_col=2,
                                  formats={3: "0.0#", 4: "0.0#", 5: "+0.0#;-0.0#;0"})
        for r in range(first, last + 1):
            s.ws.cell(row=r, column=5, value='=IF(D{0}="","",D{0}-C{0})'.format(r))
        r = s.row
        s.cell(r, 2, "小計（{}）".format(who), font=font(True), border=True)
        s.cell(r, 3, "=SUM(C{}:C{})".format(first, last), font=font(True), border=True, align=CENTER, fmt="0.0#")
        s.cell(r, 4, "=SUM(D{}:D{})".format(first, last), font=font(True), border=True, align=CENTER, fmt="0.0#")
        s.row += 1
        summary.append((who, r))

    s.heading("まとめ（数式）")
    rows = []
    for who, r in summary:
        rows.append([who, "見積もりの合計", "=C{}".format(r), "=D{}".format(r), None, "={}-C{}".format(cap, r), ""])
    hr, first, last = s.table(["担当", "", "見積もり", "実績の合計", "", "余裕（使える日−見積もり）", "メモ"], rows,
                              center_cols=(1, 3, 4, 6), formats={3: "0.0#", 4: "0.0#", 6: "0.0#"})
    s.ws.cell(row=first, column=7, value="4週目の見直しで余裕 3.25日（前は 1.5日）")
    s.ws.cell(row=first + 1, column=7, value="4週目の見直しで余裕 3日（前は 1日）")
    s.ws.cell(row=first + 2, column=7, value="4週目の見直しで余裕 0日（前は 1.5日）")
    s.para("余裕の日は、数値の調整、毎週のテスト、バグ修正（8週目を含む）、Claude が書いたコードの確認にあてる。")
    s.para("4週目の見直し（2026-11-16）：見た目の表（V-01）とつなぎ目の約束（P1-11）を C に、仮の敵の定義13種（P2-10）を B に足した。アニメの組み込みは表にアタッチするだけになったので減らした。削る順の1〜4をあと回しにした分を A と B から引いた。C は余裕が無いので、遅れたら C の作業から先に削る順を見直す。")

    s.heading("計画1のタスク（見積もりと実績を比べる）")
    rows = [[t, who, wk, dep, est, None, None] for t, who, wk, dep, est in PLAN1_TASKS]
    hr, first, last = s.table(["タスク", "担当", "週", "先に要るもの", "見積もり", "実績", "差"], [
        [r[1], r[0], r[4], r[5], r[6], r[2], r[3]] for r in rows
    ], input_cols=(4,), center_cols=(1, 3, 4, 5, 6), key_col=2, formats={3: "0.0#", 4: "0.0#", 5: "+0.0#;-0.0#;0"})
    # 列の並び：担当, タスク, 見積もり, 実績, 差, 週, 先に要るもの
    for col, h in enumerate(["担当", "タスク", "見積もり", "実績（記入）", "差", "週", "先に要るもの"], start=1):
        s.ws.cell(row=hr, column=col, value=h)
    for r in range(first, last + 1):
        s.ws.cell(row=r, column=5, value='=IF(D{0}="","",D{0}-C{0})'.format(r))
    r = s.row
    s.cell(r, 2, "合計", font=font(True), border=True)
    s.cell(r, 3, "=SUM(C{}:C{})".format(first, last), font=font(True), border=True, align=CENTER, fmt="0.0#")
    s.cell(r, 4, "=SUM(D{}:D{})".format(first, last), font=font(True), border=True, align=CENTER, fmt="0.0#")
    s.row += 1
    s.para("実績は、そのタスクに実際にかかった作業日（0.25 刻みでよい）。例：半日なら 0.5。")


CHAR_ART = [
    ("試作（絵柄・色の数・頭身を決め、パワースーツとクモ型のラフ）", "—", "—", 1.5, 1),
    ("パワースーツ（プレイヤー）", "32×32", "待機4／走り6／被弾1／倒れる4／撃つ2×武器3種", 5, 2),
    ("クモ型（モデル3）", "32×32", "歩く4／壊れる3＋自爆型の差分（0.5）", 2, 3),
    ("警備ロボ（モデル1）", "32×32", "待機2／構え2／撃つ2／壊れる3＋範囲型の差分（0.5）", 2, 3),
    ("多連装ロボ（モデル2）", "32×32", "待機2／構え2／撃つ2／壊れる3＋五発連射型の差分（0.5）", 2, 4),
    ("金属の塊（中ボス）", "32×32（2倍表示）", "うごめく4／割れる2／消える3", 2, 4),
    ("二足メカ（ボスA）", "32×32（2倍表示）", "歩く4／ため2／突進3／ハッチが開く3／壊れる4", 3, 5),
    ("作業ロボ（モデル6）", "32×32", "歩く4／振る2／壊れる3", 1.5, 5),
    ("火炎放射ロボ（モデル4）", "32×32", "歩く4／放射2／壊れる3", 1.5, 6),
    ("送電ロボ（モデル5）", "32×32", "浮く2／ため2／壊れる3", 1.5, 6),
    ("時限ロボ（モデル7）", "32×32", "歩く4／壊れる3", 1.5, 6),
    ("中枢機械（最後のボス）", "32×32（2倍表示）", "待機4／突進3／撃つ3／呼ぶ3／壊れる4", 3.5, 7),
    ("直しと統一", "—", "—", 1, 8),
]
CHAR_MEASURES = [
    ("1 同じモデルの2種の差分を描かず、大きさと予兆の違いだけで見分ける", 1.5, ""),
    ("2 「壊れる」のコマを描かず、共通の爆発エフェクトと部品が飛ぶ動き（プログラム）で出す", 2, "プログラマー（敵の区分）が約0.5人日増える（見積もりに入れてある）"),
    ("3 中枢機械の「呼ぶ」を描かず、目が光るだけにする", 1, ""),
    ("4 送電ロボの「浮く」と作業ロボの「振る」をプログラムの揺れと回転で出す", 1, "プログラマー（敵の区分）が増える（2 と合わせて約0.5人日）"),
    ("5 パワースーツの武器を別の絵にして手元に重ねる。撃つコマは1組だけ", 0.5, "プログラマー（プレイヤーの区分）のアニメの組み込みが少し増える"),
]
UI_ART = [
    ("数字と記号のフォントの確認（★ ⏱ × などを描き足す）", "—", "フリー素材のフォントに足りない記号（UI の絵で描く）", 0.5, 2),
    ("操作案内の絵（最小版は2週目）", "—", "矢印キー、マウス、手の動きのアニメ（キーに英字を描かない）", 2, 7),
    ("カードの枠", "縦長・9スライス", "通常／選んでいる／★の段階表示（UI の絵）", 2.5, 3),
    ("武器のアイコン 3種", "256×256 くらい", "銃・レーザー・ランチャー", 1, 3),
    ("強化のアイコン（15種、カード26枚分。半分は4週目）", "256×256 くらい", "本体の絵 約20枚＋向きの印 約8個", 10, 6),
    ("画面のレイアウト", "—", "ホーム、武器選択、カード選択、クリア、死亡、一時停止（縦長）", 1.5, 4),
    ("HUD", "—", "HPバー、経験値バー、ボスのHPバー、コイン、23/50 の枠、武器と強化の一覧の枠", 3.5, 5),
    ("ボタンとピクトグラム", "128×128 くらい", "▶ ⏸ ↻ 🏠 🔊 🏆 💀 ⚠ ⏱ ♥ ★ × など約12個", 2, 7),
    ("直しと統一", "—", "実際の画面で見て、色・大きさ・並びを直す（新しい絵は足さない）", 3, 8),
]
UI_MEASURES = [
    ("1 操作案内の絵は最小版のまま使い、完成版を作らない", 1, ""),
    ("2 6 と 11 の向きの印は、ボタン用の矢印のピクトグラムを流用する", 1, ""),
    ("3 ネタ系の強化のアイコンを作らない（中身が決まるまで）", 0.5, ""),
]


def build_art_effort(b):
    s = b.sheet("工数_絵", "絵の担当の工数", WORLD + " §4〜§7", [46, 12, 46, 10, 10, 12], has_inputs=True)
    s.para("どの対策を採るかは、デザイナーとチームで決める（2週目の終わりの見直しで）。「採用」に ○ を書くと、採用後の合計が変わる。")
    s.heading("使える日数（調整値）")
    cap_row = s.row
    s.table(["項目", "人日", "メモ", "", "", ""], [
        ("1人が使える作業日", 24, "週3日×8週"),
        ("新しい絵に使える日（7週目の終わりまで）", 21, "8週目の3日は直しと統一だけ"),
    ], input_cols=(2,))
    cap_all = "$B${}".format(cap_row + 1)
    cap_new = "$B${}".format(cap_row + 2)

    def art_block(title, items, measures, who):
        s.heading(title)
        hr, first, last = s.table(["素材", "大きさ", "動き・内容", "人日", "期限（週）", ""],
                                  [list(x) + [""] for x in items], center_cols=(2, 4, 5), formats={4: "0.0#"})
        s.ws.cell(row=hr, column=5, value="期限（週）")
        r = s.row
        s.cell(r, 1, "合計（対策なし）", font=font(True), border=True)
        s.cell(r, 4, "=SUM(D{}:D{})".format(first, last), font=font(True), border=True, align=CENTER, fmt="0.0#")
        s.cell(r + 1, 1, "7週目までの新しい絵", font=font(True), border=True)
        s.cell(r + 1, 4, '=SUMIF(E{}:E{},"<=7",D{}:D{})'.format(first, last, first, last), font=font(True), border=True, align=CENTER, fmt="0.0#")
        total, new = "D{}".format(r), "D{}".format(r + 1)
        s.row = r + 2
        s.heading(who + "の対策")
        mh, mf, ml = s.table(["対策", "減る人日", "影響", "採用（○）", "", ""],
                             [[m, d, note, None] for m, d, note in measures], input_cols=(4,),
                             center_cols=(2, 4), key_col=1, formats={2: "0.0#"})
        r = s.row
        rows = [
            ("全部の対策をした場合の合計", "={}-SUM(B{}:B{})".format(total, mf, ml)),
            ("採用した対策だけの合計", '={}-SUMIF(D{}:D{},"○",B{}:B{})'.format(total, mf, ml, mf, ml)),
            ("採用した対策だけの、7週目までの新しい絵", '={}-SUMIF(D{}:D{},"○",B{}:B{})'.format(new, mf, ml, mf, ml)),
            ("はみ出す日数（合計−使える日。マイナスなら収まる）", "=B{}-{}".format(r + 1, cap_all)),
            ("はみ出す日数（新しい絵−使える日）", "=B{}-{}".format(r + 2, cap_new)),
        ]
        for i, (label, f) in enumerate(rows):
            s.cell(r + i, 1, label, font=font(True), border=True)
            s.cell(r + i, 2, f, font=font(True), border=True, align=CENTER, fmt="+0.0#;-0.0#;0" if i >= 3 else "0.0#")
        s.row = r + len(rows)

    art_block("キャラ担当の素材", CHAR_ART, CHAR_MEASURES, "キャラ担当")
    art_block("スキル系UI担当の素材", UI_ART, UI_MEASURES, "スキル系UI担当")
    s.heading("フリー素材（プログラマー、約3人日）")
    s.para("プログラマー（進行と UI の区分）の見積もり（フリー素材の取り込み 2.5＋仮アイコン 0.5）に入っている。中身は絵の方針シート。仮アイコンは、前の版では UI担当が作る予定だった（UI担当の −3.5人日）。")
    s.heading("デザイナー（補助）の作業")
    s.table(["作業", "", "内容", "", "", ""], [
        ("背景の飾り小物", "", "フィールドに置く飾り（配管、ケーブル、ランプ、床の傷など）。文字や番号を描かない。フリー素材で足りない分を補う"),
        ("キービジュアル", "", "宣伝用の一枚絵（文字なし）。ゲームの外で使う"),
        ("クリア画面の一枚絵", "", "🏆 の後ろに出す絵。届くまでは 🏆 だけで出す"),
    ])
    s.para("どれもほかの担当の作業を待たずに始められ、ほかの担当もこの作業を待たない。届いた時点で差し込む。")


SCHEDULE = [
    (1, "移動・自動射撃・敵1体が動く。データ形式、CLAUDE.md、ブランチの運用を決める（計画1）",
     "ドット絵の大きさと色の決定、試作（パワースーツとクモ型のラフ）。フリー素材の候補を集める", "", "計画1"),
    (2, "計画1の Core（データ形式、移動ベクトル、照準と連射、HP、ウェーブの進行）",
     "パワースーツの完成。アイコンの試作、操作案内の最小版（UI担当）。仮アイコンはプログラマーがフリー素材で用意", "見積もりと実績を比べる", "計画1"),
    (3, "コーディング規則と実行順の土台（P1-00）。予定より約2週遅れ",
     "クモ型、警備ロボ、カードの枠、武器のアイコン", "", "P1-00"),
    (4, "土台と計画1：見た目の表（V-01）、つなぎ目の約束（P1-11）、タスク0（P2-00）、文字ゼロ、プレイヤーと弾、追う敵と予兆、フィールドと HUD",
     "多連装ロボ、中ボス、強化のアイコンの半分、画面のレイアウト", "1ステージが動く", "計画1"),
    (5, "成長（計画2）：経験値とコイン、レベルアップとカード、強化の仕組みと前半、武器3種、敵3種、仮の敵の定義13種、ダメージ数字",
     "ボスA、ハンマーの作業ロボ、HUD", "毎週のプレイテストを始める", "計画2"),
    (6, "全体の流れ（計画3）：50ウェーブの仮の構成、障害物のパターン、中ボス、ボスA、ホーム・武器を選ぶ画面・結果画面、保存、一時停止",
     "火炎ロボ、送電ロボ、時限ロボ、強化のアイコンの残り", "最初から最後まで遊べる（一番大事な節目）。アイコンの期限", "計画3"),
    (7, "中身を揃える（計画4・5）：強化の残り、敵の残り、最後のボス、チュートリアル、カードの実演アニメ、照明、手触り、音。届いた絵を見た目の表にアタッチする",
     "最後のボス、ボタンのピクトグラム、操作案内の完成版", "新しい絵の期限", "計画4・5"),
    (8, "新機能禁止。バグ修正と最終テスト。最後のボスの絵を入れて調整。Windows と Mac のビルド",
     "新しい絵は入れない。直しと統一だけ", "提出", "—"),
]


def build_schedule(b):
    s = b.sheet("スケジュール", "スケジュール（8週間）", SPEC + " §13、" + ROADMAP, [8, 12, 12, 9, 44, 40, 24, 10], has_inputs=True)
    r = s.row
    s.cell(r, 1, "開始日", font=font(True))
    s.ws.merge_cells(start_row=r, start_column=1, end_row=r, end_column=2)
    c = s.cell(r, 3, PROJECT_START, fill=fill(C_INPUT), border=True, fmt="yyyy/m/d", align=CENTER)
    s.cell(r, 5, "1週目の月曜日。ここを変えると、このシートと作業工程シートの日付がすべて変わる。", font=font(size=9, color=C_GRAY))
    start_ref = "'スケジュール'!$C${}".format(r)
    b.start_ref = start_ref
    s.cell(r + 1, 1, "今日", font=font(True))
    s.ws.merge_cells(start_row=r + 1, start_column=1, end_row=r + 1, end_column=2)
    s.cell(r + 1, 3, "=TODAY()", border=True, fmt="yyyy/m/d", align=CENTER)
    s.cell(r + 2, 1, "今は何週目", font=font(True))
    s.ws.merge_cells(start_row=r + 2, start_column=1, end_row=r + 2, end_column=2)
    s.cell(r + 2, 3, '=IF(C{0}<C{1},"開始前",IF(C{0}>C{1}+55,"終了",INT((C{0}-C{1})/7)+1))'.format(r + 1, r),
           border=True, align=CENTER)
    s.row = r + 4
    b.input_cells = getattr(b, "input_cells", []) + [("スケジュール", "C{}".format(r))]

    s.heading("週ごとの予定")
    rows = [[w, None, None, None, prog, art, mark, plan] for w, prog, art, mark, plan in SCHEDULE]
    hr, first, last = s.table(["週", "開始日", "終了日", "今週", "プログラム", "絵", "期限・節目", "計画"],
                              rows, center_cols=(1, 2, 3, 4, 8), formats={2: "m/d", 3: "m/d"}, freeze=False)
    for rr in range(first, last + 1):
        s.ws.cell(row=rr, column=2, value="=$C${}+(A{}-1)*7".format(r, rr)).number_format = "m/d"
        s.ws.cell(row=rr, column=3, value="=B{}+6".format(rr)).number_format = "m/d"
        s.ws.cell(row=rr, column=4, value='=IF(AND(TODAY()>=B{0},TODAY()<=C{0}),"◀ 今週","")'.format(rr))
    s.ws.conditional_formatting.add("A{}:H{}".format(first, last),
                                    FormulaRule(formula=['$D{}<>""'.format(first)], fill=fill(C_DOING)))
    s.bullets([
        "絵が届くまでは、プログラマーは仮の図形で作る。絵の順番は、プログラムで使い始める順に合わせて、デザイナーが入れ替えてよい",
        "最後のボスの絵は7週目に届くので、プログラム側は6週目に仮の図形で動きを仕上げておき、届いたら差し替えるだけにする",
        "計画は1つずつ書く。前の計画の「データ形式とルール」のタスクがマージされたら、次の計画を書いてよい（ロードマップ）",
        "4週目の始め（2026-11-16）に、約2週の遅れを受けて4〜8週目を引き直した。1〜3週目は実際に行ったこと",
        "待ちを減らすため、作業工程の優先度（最優先→優先→通常）の順に進める。最優先は、ほかのタスクが待っているタスク",
        "6週目からの見直し（2026-11-28）：プログラマーは山田の1人。仕様は変えず、作業工程の作業順（1本の通し番号）の順に進める。週ごとのプログラムの欄は中身の目安。プログラマーの作業日は週5日",
    ])


TASKS = [
    # (ID, 計画, タスク, 担当, 先に要るもの, 開始週, 終了週, 見積もり, 状態, Issue, メモ)
    ("P1-00", "計画1", "コーディング規則と実行順の土台（Main・SceneBase・SceneTransform・Root Scene 方式・ArchitectureGuardTests・スキル）", "プログラマー", "P1-01", 3, 3, 1, "済み", "#4", "設計書 2026-11-14-coding-rules-design.md、2026-11-14-root-scene-design.md"),
    ("P1-01", "計画1", "土台と CLAUDE.md", "プログラマー", "", 1, 1, 0.75, "済み", "", "PR #1"),
    ("P1-02", "計画1", "データ形式と共通部品", "プログラマー", "P1-01", 1, 1, 0.5, "済み", "", "PR #1"),
    ("P1-03", "計画1", "文字ゼロとドット絵の取り込み（NoTextGuardTests、PixelArtImportPostprocessor）", "プログラマー", "P1-01", 4, 4, 0.75, "済み", "#6", ""),
    ("P1-04", "計画1", "移動ベクトル", "プログラマー", "P1-01", 1, 1, 0.5, "済み", "", "PR #1"),
    ("P1-05", "計画1", "照準と連射", "プログラマー", "P1-01", 1, 1, 0.5, "済み", "", "PR #1"),
    ("P1-06", "計画1", "HPと無敵時間", "プログラマー", "P1-01", 1, 1, 0.5, "済み", "", "PR #1"),
    ("P1-07", "計画1", "ウェーブの進行", "プログラマー", "P1-01", 1, 1, 1, "済み", "", "PR #1"),
    ("V-01", "計画1", "見た目の表の土台（CharacterVisual などの ScriptableObject、仮の絵、Tick で動くスプライトのアニメ、空の枠がないかのテスト）", "プログラマー", "P1-00", 4, 4, 1, "済み", "#49", "Data/Visuals/。絵はあとから表にアタッチするだけにする"),
    ("P1-11", "計画1", "つなぎ目の約束（狙う相手、ダメージと死亡のイベント、HUD が読む状態、状態異常、近くの敵の問い合わせ、一時停止とヒットストップ）", "プログラマー", "P1-00", 4, 4, 0.5, "済み", "#50", "A・B・C の3人で決め、型だけ先に入れる"),
    ("P1-08", "計画1", "プレイヤーと弾", "プログラマー", "P1-00, P1-02〜06, P1-11, V-01", 6, 6, 1.5, "済み", "#27", ""),
    ("P1-09", "計画1", "追う敵（Chaser）と出現予兆", "プログラマー", "P1-00, P1-02, 03, 06, P1-11, V-01", 4, 4, 2.25, "済み", "#35", ""),
    ("P1-10", "計画1", "フィールド・ウェーブの流れ・HUD（HP と 1/50）", "プログラマー", "P1-00, P1-03, 07, 08, 09", 6, 6, 1.5, "済み", "#7", ""),
    ("P2-00", "計画2", "タスク0：第3版に合わせて直す（Field_Test、WaveKind.Angel をなくす、SkillId を26枚に、CLAUDE.md）", "プログラマー", "P1-00", 4, 4, 0.5, "済み", "#8", "画面（カメラ 270×480、Player Settings 540×960）は P1-00 で済み。計画1の残りを待たずに始める"),
    ("P2-01", "計画2", "経験値とコインの落下と吸い寄せ", "プログラマー", "P2-00", 6, 6, 0.5, "済み", "#28", ""),
    ("P2-02", "計画2", "強化の仕組み（カード、重ね取り、抽選、上限）", "プログラマー", "P2-00", 6, 6, 2, "済み", "#29", "Core に置き、EditMode テストを書く"),
    ("P2-03", "計画2", "レベルアップとカード選択の画面", "プログラマー", "P2-02", 6, 6, 1, "済み", "#9", ""),
    ("P2-04", "計画2", "強化の効果（前半 約13枚。強化シートの「先に作る目安」）", "プログラマー", "P2-02", 6, 7, 6, "済み", "#30", "どれを入れるかは計画2で決める"),
    ("P2-05", "計画2", "武器3種（銃・レーザー・ランチャー）", "プログラマー", "P1-08", 6, 7, 2.5, "済み", "#31", ""),
    ("P2-06", "計画2", "敵3種の追加（単発攻撃型・三発扇型・自爆型）と予兆線", "プログラマー", "P1-09", 5, 5, 2.4, "済み", "#36", ""),
    ("P2-07", "計画2", "ダメージ数字", "プログラマー", "P1-10", 6, 7, 0.5, "済み", "#10", ""),
    ("P2-08", "計画2", "仮アイコン（フリー素材）と操作案内の最小版の組み込み", "プログラマー", "P2-00", 6, 7, 0.5, "済み", "#11", ""),
    ("P2-09", "計画2", "HUD の残り（経験値バー、★n、コイン、武器と強化のアイコン一覧）", "プログラマー", "P2-03", 6, 7, 1.5, "済み", "#12", ""),
    ("P2-10", "計画2", "仮の敵の定義13種（動きは Chaser、見た目は仮の図形）", "プログラマー", "P1-09, V-01", 4, 5, 0.5, "済み", "#48", "P3-01 が敵の区分の作業を待たずに 50ウェーブを組めるようにする"),
    ("P3-01", "計画3", "50ウェーブの仮の構成", "プログラマー", "P1-07, P2-10", 6, 6, 2, "済み", "#13", ""),
    ("P3-02", "計画3", "障害物のパターン6つとウェーブごとの切り替え（ObstacleLayout）", "プログラマー", "P2-00", 6, 7, 1.5, "済み", "#14", ""),
    ("P3-03", "計画3", "中ボス（分裂、Splitter）と ⚠", "プログラマー", "P2-06", 6, 6, 1.5, "済み", "#37", ""),
    ("P3-04", "計画3", "ボスA（ウェーブ10の形）とボスの HP バー", "プログラマー", "P2-06", 6, 6, 2.5, "済み", "#38", ""),
    ("P3-05", "計画3", "Root と Home、クリア画面と死亡画面", "プログラマー", "P2-00", 6, 6, 1, "済み", "#15", "Root・Home・Result・Pause のシーンの骨組みは P1-00 で作った。ここでは画面を作る"),
    ("P3-06", "計画3", "武器を選ぶ画面", "プログラマー", "P2-05", 6, 7, 0.5, "済み", "#16", ""),
    ("P3-07", "計画3", "保存（JSON。前回の武器を含む）", "プログラマー", "P3-05", 6, 7, 0.5, "済み", "#17", ""),
    ("P3-08", "計画3", "一時停止メニュー", "プログラマー", "P3-05", 6, 7, 0.5, "済み", "#18", ""),
    ("P3-09", "計画3", "デバッグ操作（保存を消す、好きなウェーブから、好きな強化を取る）", "プログラマー", "P3-07", 6, 7, None, "済み", "#19", "余裕の日を使う"),
    ("P4-01", "計画4", "強化の効果（残り 約13枚）", "プログラマー", "P2-04", 7, 7, 4.5, "済み", "#32", "マルチショット・エネミーバウンドは #85、死亡時の爆発は #86 で足した（12/3〜12/4）。ネタ系は中身が決まっていないので抽選の重みを 0 にしている"),
    ("P4-02", "計画4", "敵4種（単発範囲型・ハンマー回転型・五発連射型・地面燃焼型）", "プログラマー", "P2-06", 7, 7, 3.2, "済み", "#39", ""),
    ("P4-03", "計画4", "敵2種（落雷型・時間制限型）", "プログラマー", "P2-06", 7, 7, 1.6, "済み", "#40", ""),
    ("P4-04", "計画4", "ボスAの強化版（20 から範囲攻撃、30・40 は強化）", "プログラマー", "P3-04", 7, 7, 0.5, "済み", "#41", "20 から溜めて範囲攻撃（12/4 に足した。#89）。30・40 は HP と速さも上げる"),
    ("P4-05", "計画4", "最後のボス（絵が届くまでは仮の図形）", "プログラマー", "P3-04", 6, 6, 2, "済み", "#42", "雑魚を呼ぶも最初の PR（#73、11/28）で入れた。絵は W8-01 で入れた"),
    ("P4-06", "計画4", "被弾の白い光りのシェーダーと強化版の色", "プログラマー", "P2-06", 7, 7, 1, "済み", "#43", ""),
    ("P4-07", "計画4", "プログラムで出す敵の動き（揺れ、回転、点滅）", "プログラマー", "P2-06", 7, 7, 1, "済み", "#44", ""),
    ("P4-08", "計画4", "チュートリアル（ウェーブ0）", "プログラマー", "P2-03", 7, 7, 2, "済み", "#20", ""),
    ("P4-09", "計画4", "カードの実演アニメ", "プログラマー", "P2-03", 7, 7, 3, "済み", "#21", ""),
    ("P4-10", "計画4", "10ウェーブごとの照明の変化", "プログラマー", "P3-01", 7, 7, 0.5, "済み", "#22", ""),
    ("P4-11", "計画4", "難易度の調整", "全員", "P3-01", 7, 7, None, "済み", "#109 #115 #121", "余裕の日を使う。第1案（#109）・第2案（#115、作業順 34c）・第3案（#121、作業順 34e。段階の間隔と後半の HP）で調整した"),
    ("P5-01", "計画5", "手触り（ヒットストップ、画面の揺れ）", "プログラマー", "P2-05", 7, 7, 2, "済み", "#33", ""),
    ("P5-02", "計画5", "効果音と BGM", "プログラマー", "P3-05", 7, 7, 1, "済み", "#23", ""),
    ("P5-03", "計画5", "アイコンの統一、届いた絵の差し替え、素材一覧の最終確認", "全員", "", 7, 7, None, "済み", "#114", "アイコンが届かなくても出せるよう、仮の絵を見分けやすく描き直す"),
    ("P5-04", "計画5", "プレイヤーのアニメの組み込み（武器3種）", "プログラマー", "V-01", 6, 7, 0.25, "済み", "#34", "絵が届かないので、表記の要らないフリー素材（CC0）で武器3種の絵を作って見た目の表にアタッチした（PR #150）"),
    ("P5-05", "計画5", "敵のアニメの組み込み", "プログラマー", "V-01", 6, 7, 1, "済み", "#45 #148", "届いた絵は #45 でアタッチした。仮の図形のままだった5体（ボスA・地面燃焼型・落雷型・ハンマー回転型・時間制限型）は、フリー素材（CC0）で作って #148 でアタッチした（PR #151）"),
    ("P5-06", "計画5", "フリー素材の取り込みと docs/assets-list.md", "プログラマー", "", 1, 7, 2.5, "済み", "#24", ""),
    ("W8-01", "8週目", "最後のボスの絵を入れて調整、ボスの動きの調整", "プログラマー", "P4-05", 8, 8, 1, "済み", "#46", "最後のボスはフリー素材（CC0）の絵を入れた（PR #139）"),
    ("W8-02", "8週目", "バグ修正と最終テスト", "全員", "", 8, 8, None, "作業中", "#110", "新しい機能は入れない"),
    ("W8-03", "8週目", "Windows と Mac のビルド（縦長のウィンドウ）", "プログラマー", "", 8, 8, 1, "作業中", "#25", "PR #98 と全画面の直し（#147）はマージ済み。Windows の PC での起動の確認が残り。Mac 版は操作して確かめた。Windows 版はこの Mac で作れるところまで（起動は Windows の PC で）"),
    ("W8-04", "8週目", "保存を増やす（ランキング・統計・音量）", "プログラマー", "P3-07", 8, 8, 0.5, "済み", "#123", "ファイルの版を 3 にし、版2までのファイルは読み替える"),
    ("W8-05", "8週目", "タイトル画面とゲームの名前の変更", "プログラマー", "", 8, 8, 0.5, "済み", "#124", "名前はピクトガンマン（Product Name は Pictogunman）"),
    ("W8-06", "8週目", "ランキング画面", "プログラマー", "W8-04", 8, 8, 0.5, "済み", "#125", "ホームの 🏆 で重ねて開く。メダルは仮の絵"),
    ("W8-07", "8週目", "⚙ 設定画面（音量）", "プログラマー", "W8-04", 8, 8, 0.5, "済み", "#126", "手が空いたら足す候補の3から前倒し。ホームと一時停止の ⚙ で重ねて開く"),
    ("W8-08", "8週目", "UI の見直し（画面を撮ってデザインのスキルで直す）", "プログラマー", "W8-05, W8-06, W8-07", 8, 8, 1, "済み", "#127", "画面を撮って選んだ4件：⏸ ボタンと HUD の武器の絵、⏸ とカード選びの暗幕、武器選びの板。あとからタイトル画面の組み直し（名前の文字を足した）"),
    ("W8-09", "8週目", "強化のアイコンを Asset Store の素材に差し替え", "プログラマー", "W8-08", 8, 8, 0.5, "済み", "#133", "Rasterloom の無料の線の絵を元に26枚を組み立てる。素材のファイルはリポジトリに入れない"),
    ("W8-10", "8週目", "タイトルとホームに背景と演出を足す", "プログラマー", "W8-05, W8-08", 8, 8, 0.5, "済み", "#143", "3案から「影が横切る」を選んだ。人とロボットの影が2段で歩き、粒が漂う。入りは黒から明るくして下から順に出す。絵は tools/art/build_menu_backdrop.py で描く"),
    ("W8-12", "8週目", "バトル中の HUD の作り直し（縁・⏸・アイコン・HP・経験値バー）", "プログラマー", "W8-08", 8, 8, 1, "済み", "#160 #168", "12/20 のプレイテストの指摘。左上にコイン・★と経験値バー・絵の一覧をまとめ、下の HP とウェーブの番号をやめ、頭上の HP に白い帯（遅れて縮む）を足した。強化のマスは分類の色"),
    ("W8-14", "8週目", "ウェーブ50のあとのエンドレスモード", "プログラマー", "W8-12", 8, 8, 2.5, "作業中", "#162", "12/20 のプレイテストの指摘。50 をクリアしたら止まらずに 51 から続け（26〜50 をくり返す）、倒れたらクリアとして ∞ と到達ウェーブを記録する。ランキングは到達ウェーブの多い順"),
    ("W8-16", "8週目", "戦いの背景と障害物をサイバーパンク風にする", "プログラマー", "", 8, 8, 1, "進行中", "#164", "Industrial Tileset - Free の工場のタイルと青緑のネオンの線。床と壁はマスの位置で切れ端を選ぶタイルにした"),
    ("T-01", "毎週", "初見の人でプレイテスト（合格ラインシートに記録）", "全員", "P2-03", 5, 8, None, "未着手", "", "その週に手の空いている人"),
    ("ART-01", "絵", "試作（絵柄、パワースーツとクモ型のラフ）", "キャラ担当", "", 1, 1, 1.5, "未着手", "", ""),
    ("ART-02", "絵", "パワースーツ（プレイヤー）", "キャラ担当", "ART-01", 1, 2, 5, "未着手", "", ""),
    ("ART-03", "絵", "クモ型・警備ロボ", "キャラ担当", "ART-01", 3, 3, 4, "未着手", "", ""),
    ("ART-04", "絵", "多連装ロボ・金属の塊（中ボス）", "キャラ担当", "ART-01", 4, 4, 4, "未着手", "", ""),
    ("ART-05", "絵", "二足メカ（ボスA）・作業ロボ", "キャラ担当", "ART-01", 5, 5, 4.5, "未着手", "", ""),
    ("ART-06", "絵", "火炎放射ロボ・送電ロボ・時限ロボ", "キャラ担当", "ART-01", 6, 6, 4.5, "未着手", "", ""),
    ("ART-07", "絵", "中枢機械（最後のボス）", "キャラ担当", "ART-01", 7, 7, 3.5, "未着手", "", "新しい絵の期限"),
    ("ART-08", "絵", "キャラの直しと統一", "キャラ担当", "", 8, 8, 1, "未着手", "", ""),
    ("UI-01", "絵", "フォントの記号の描き足し", "スキル系UI担当", "", 2, 2, 0.5, "未着手", "", ""),
    ("UI-02", "絵", "操作案内の絵（最小版 2週目、完成版 7週目）", "スキル系UI担当", "", 2, 7, 2, "未着手", "", ""),
    ("UI-03", "絵", "カードの枠・武器のアイコン", "スキル系UI担当", "", 3, 3, 3.5, "未着手", "", ""),
    ("UI-04", "絵", "強化のアイコン（半分は4週目、残りは6週目）", "スキル系UI担当", "", 4, 6, 10, "未着手", "", "アイコンの期限は6週目"),
    ("UI-05", "絵", "画面のレイアウト", "スキル系UI担当", "", 4, 4, 1.5, "未着手", "", ""),
    ("UI-06", "絵", "HUD", "スキル系UI担当", "", 5, 5, 3.5, "未着手", "", ""),
    ("UI-07", "絵", "ボタンとピクトグラム", "スキル系UI担当", "", 7, 7, 2, "未着手", "", ""),
    ("UI-08", "絵", "UI の直しと統一", "スキル系UI担当", "", 8, 8, 3, "未着手", "", ""),
    ("EX-01", "絵", "背景の飾り小物", "デザイナー（補助）", "", None, None, None, "未着手", "", "届いた時点で差し込む"),
    ("EX-02", "絵", "キービジュアル", "デザイナー（補助）", "", None, None, None, "未着手", "", "ゲームの外で使う"),
    ("EX-03", "絵", "クリア画面の一枚絵", "デザイナー（補助）", "", None, None, None, "未着手", "", "届くまでは 🏆 だけで出す"),
]


# 6週目からの見直し（2026-11-28）。最優先＝ほかのタスクが待っている／優先＝最初から最後まで遊べる（6週目の節目）に要る
PRIORITY_TOP = ["P1-08", "P1-10", "P3-05", "P2-02", "P2-03", "P3-04"]
PRIORITY_HIGH = ["P2-01", "P3-01", "P4-05", "P2-05", "P3-07", "P2-04"]
PRIORITIES = ["最優先", "優先", "通常"]

# 6週目からの作業順（1本の通し番号。Issue のタイトルの頭の「01」など）。
# ①最初から最後まで遊べる 01〜09／②全体の流れの残り 10〜19／③中身を揃える 20〜25／④仕上げ 26〜35
WORK_ORDER = [
    "P1-08", "P1-10", "P3-05", "P2-01", "P2-02", "P2-03", "P3-01", "P3-04", "P4-05",
    "P2-05", "P3-06", "P3-07", "P3-08", "P2-08", "P2-09", "P2-07", "P3-02", "P3-09", "P2-04",
    "P4-01", "P4-02", "P4-03", "P4-04", "P4-08", "P4-09",
    "P4-06", "P4-07", "P4-10", "P5-01", "P5-02", "P5-06", "P5-04", "P5-05", "W8-01", "W8-03",
]

# 5週目までの作業順（3人のころ。済みのタスクは Issue のタイトルがこの番号のまま）
WORK_ORDER_3 = {
    "A": ["P1-08", "P2-05", "P2-02", "P2-01", "P2-04", "P4-01", "P5-01", "P5-04"],
    "B": ["P1-09", "P2-10", "P2-06", "P3-03", "P3-04", "P4-02", "P4-06", "P4-07", "P4-04", "P4-03", "P4-05", "P5-05", "W8-01"],
    "C": ["P1-03", "V-01", "P1-11", "P2-00", "P1-10", "P2-03", "P3-05", "P2-08", "P2-07", "P2-09", "P3-01", "P3-02",
          "P3-06", "P3-07", "P3-08", "P3-09", "P4-09", "P4-08", "P4-10", "P5-02", "P5-06", "W8-03"],
}


def priority_of(tid, status):
    if status == "済み":
        return ""
    if tid in PRIORITY_TOP:
        return "最優先"
    if tid in PRIORITY_HIGH:
        return "優先"
    return "通常"


# あとから差し込んだタスク（入れたい所の番号に a・b・c を付ける）
WORK_ORDER_INSERTED = {"P4-11": "33a", "P5-03": "34b", "W8-02": "35a",
                       "W8-04": "34f", "W8-05": "34g", "W8-06": "34h", "W8-07": "34i", "W8-08": "34j",
                       "W8-09": "34k", "W8-10": "35h", "W8-12": "35n", "W8-14": "35p", "W8-16": "35r"}


def work_order_of(tid):
    if tid in WORK_ORDER_INSERTED:
        return WORK_ORDER_INSERTED[tid]
    if tid in WORK_ORDER:
        return "{:02d}".format(WORK_ORDER.index(tid) + 1)
    for who, ids in WORK_ORDER_3.items():
        if tid in ids:
            return "{}-{:02d}".format(who, ids.index(tid) + 1)
    return ""


def build_tasks(b):
    widths = [8, 8, 46, 12, 14, 6, 6, 8, 10, 8, 18, 7, 7] + [4] * 8 + [30, 8, 8]
    s = b.sheet("作業工程", "作業工程（全タスク）", ROADMAP + "、計画1、" + WORLD, widths, has_inputs=True)
    # タスク一覧を上に置き、固定するのは見出しの行までにする（担当ごとの集計と説明は表の下）
    week_row = s.row
    s.row += 1
    headers = ["ID", "計画", "タスク", "担当", "先に要るもの", "開始週", "終了週", "見積もり", "状態", "Issue",
               "ブランチ", "開始日", "終了日"] + [w for w in range(1, 9)] + ["メモ", "作業順", "優先度"]
    rows = []
    for t in TASKS:
        tid, plan, name, who, dep, ws, we, est, st, issue, memo = t
        rows.append([tid, plan, name, who, dep, ws, we, est, st, issue, "", None, None] + [None] * 8
                    + [memo, work_order_of(tid), priority_of(tid, st)])
    hr, first, last = s.table(headers, rows, input_cols=(9, 10, 11), center_cols=tuple(range(4, 22)) ,
                              key_col=1, formats={8: "0.0#", 12: "m/d", 13: "m/d"}, freeze=False)
    s.ws.freeze_panes = s.ws.cell(row=hr + 1, column=4)
    for i in range(8):
        col = 14 + i
        c = s.ws.cell(row=hr, column=col)
        c.number_format = '"W"0'
    start = b.start_ref
    for r in range(first, last + 1):
        s.ws.cell(row=r, column=12, value='=IF(F{0}="","",{1}+(F{0}-1)*7)'.format(r, start)).number_format = "m/d"
        s.ws.cell(row=r, column=13, value='=IF(G{0}="","",{1}+(G{0}-1)*7+6)'.format(r, start)).number_format = "m/d"
        for i in range(8):
            col = 14 + i
            L = get_column_letter(col)
            s.ws.cell(row=r, column=col,
                      value='=IF(OR($F{0}="",$G{0}=""),"",IF(AND({1}${2}>=$F{0},{1}${2}<=$G{0}),"■",""))'.format(r, L, hr))
    # 今週の印
    for i in range(8):
        col = 14 + i
        L = get_column_letter(col)
        c = s.ws.cell(row=week_row, column=col,
                      value='=IF(AND(TODAY()>={0}+({1}${2}-1)*7,TODAY()<={0}+({1}${2}-1)*7+6),"▼","")'.format(start, L, hr))
        c.font = font(True, 10, "C00000")
        c.alignment = CENTER
    s.cell(week_row, 13, "今週 →", font=font(size=9, color=C_GRAY), align=Alignment(horizontal="right"))
    s.ws.auto_filter.ref = "A{}:{}{}".format(hr, get_column_letter(len(headers)), last)
    add_list_validation(s.ws, STATUS, "I{}:I{}".format(first, last))
    add_list_validation(s.ws, OWNERS, "D{}:D{}".format(first, last))
    bars = "N{}:U{}".format(first, last)
    s.ws.conditional_formatting.add(bars, CellIsRule(operator="equal", formula=['"■"'], fill=fill(C_BAR), font=Font(color=C_BAR)))
    s.ws.conditional_formatting.add("I{}:I{}".format(first, last), CellIsRule(operator="equal", formula=['"済み"'], fill=fill(C_DONE)))
    s.ws.conditional_formatting.add("I{}:I{}".format(first, last), CellIsRule(operator="equal", formula=['"作業中"'], fill=fill(C_DOING)))
    s.ws.conditional_formatting.add("I{}:I{}".format(first, last), CellIsRule(operator="equal", formula=['"PR確認中"'], fill=fill(C_DOING)))
    s.ws.conditional_formatting.add("X{}:X{}".format(first, last), CellIsRule(operator="equal", formula=['"最優先"'], fill=fill("F4B6B6"), font=Font(bold=True)))
    s.ws.conditional_formatting.add("X{}:X{}".format(first, last), CellIsRule(operator="equal", formula=['"優先"'], fill=fill(C_DOING)))
    for r in range(first, last + 1):
        for col in (23, 24):
            s.ws.cell(row=r, column=col).alignment = CENTER

    s.para("1タスク＝1 Issue＝1ブランチ。Issue のタイトルは「作業順 [ID] タスク名」にする（例：05 [P2-02] 強化の仕組み）。"
           "6週目からプログラマーは1人なので、作業順は1本の通し番号（01〜35）。この順に進める。タスクが増えたら、入れたい所の番号に a・b を付ける（例 05a）。"
           "5週目までに終わったタスクは、3人のころの「担当-その人の何番目の作業か」（例 B-04）のまま。"
           "優先度：最優先＝ほかのタスクが待っている（先に終わらせる）／優先＝次の節目に要る／通常＝それ以外。済みのタスクは空欄。"
           "状態の正本は GitHub の Issue と PR。プログラマー（山田）が毎週この表に写す。見積もりは設計書 §13 から割り振った目安。"
           "タスクを足すときは表の途中に行を挿入する（下の集計の範囲が広がるように）。")
    s.heading("担当ごとの進み具合（数式）")
    s_hr, s_first, s_last = s.table(["担当", "件数", "済み", "作業中・PR確認中", "見積もりの合計", "進み具合"], [
        [o, None, None, None, None, None] for o in OWNERS
    ], center_cols=(1, 2, 3, 4, 5, 6))
    total_row = s.row
    s.cell(total_row, 1, "合計", font=font(True), border=True)
    s.row += 1
    D = "$D${}:$D${}".format(first, last)
    I = "$I${}:$I${}".format(first, last)
    H = "$H${}:$H${}".format(first, last)
    for r in range(s_first, s_last + 1):
        s.ws.cell(row=r, column=2, value="=COUNTIF({},A{})".format(D, r))
        s.ws.cell(row=r, column=3, value='=COUNTIFS({},A{},{},"済み")'.format(D, r, I))
        s.ws.cell(row=r, column=4, value='=COUNTIFS({0},A{1},{2},"作業中")+COUNTIFS({0},A{1},{2},"PR確認中")'.format(D, r, I))
        s.ws.cell(row=r, column=5, value="=SUMIF({},A{},{})".format(D, r, H)).number_format = "0.0#"
        s.ws.cell(row=r, column=6, value='=IF(B{0}=0,"",C{0}/B{0})'.format(r)).number_format = "0%"
    for col, f in [(2, "=SUM(B{}:B{})"), (3, "=SUM(C{}:C{})"), (4, "=SUM(D{}:D{})"), (5, "=SUM(E{}:E{})")]:
        s.cell(total_row, col, f.format(s_first, s_last), font=font(True), border=True, align=CENTER,
               fmt="0.0#" if col == 5 else "General")
    s.cell(total_row, 6, '=IF(B{0}=0,"",C{0}/B{0})'.format(total_row), font=font(True), border=True, align=CENTER, fmt="0%")


def build_cuts(b):
    s = b.sheet("削る順と足す候補", "遅れたときに削る順・手が空いたら足す候補", SPEC + " §13", [8, 64, 30])
    s.heading("遅れたときに削る順")
    s.table(["順", "削るもの", "メモ"], [
        ("1", "ネタ系の強化", "あと回しにした（2026-11-16）。中身が決まっていないので、今も抽選に出さない（重み 0）"),
        ("2", "最後のボスの「雑魚を呼ぶ」", "あと回しにしたが、最後のボスの PR（#73、11/28）で一緒に作った"),
        ("3", "ボスAの範囲攻撃", "あと回しにしたが、12/4 に足した（#89）。20 から溜めて範囲攻撃"),
        ("4", "強化の一部の種類（マルチショット、エネミーバウンド、死亡時の爆発の縦と横）", "あと回しにしたが、12/3〜12/4 に足した（#85・#86）"),
        ("5", "敵の種類を減らすかどうかを山田が決める", "6週目からの見直し（2026-11-28）で削らないと決めた。敵10種は仕様メモで決まったので、Claude の判断では削らない"),
    ], center_cols=(1,))
    s.para("4週目の始めに約2週の遅れが分かったので、1〜4 は先に「あと回し」にした。作らない前提で見積もり、手が空いたら下の足す候補として戻す。2〜4 は 6〜7週目（11/28〜12/4）に戻して作った。1 は中身が決まっていないので残っている。")
    s.para("予兆表示、チュートリアル、カードの実演アニメは「初見で分かる」の柱なので最後まで削らない。", bold=True)
    s.para("絵が間に合わないときは、表記の要らないフリー素材（CC0）を色のルールに合わせて塗り替えて出す。それも無いときは、仮の図形か、ほかの絵の色違いで出す。8週目（12/18）に、プレイヤー（武器3種）と、仮の図形のままだった敵5体（ボスA・地面燃焼型・落雷型・ハンマー回転型・時間制限型）をフリー素材に替えた（素材一覧）。仮の絵は控えとして残し、届いた絵があれば見た目の表の枠を付け替える。")
    s.heading("手が空いたら足す候補（上から）")
    s.table(["順", "足すもの", "必要なもの"], [
        ("1", "ネタ系の強化（マルチショット、エネミーバウンド、死亡時の爆発は 12/3〜12/4 に足した）", "中身を決めること"),
        ("2", "ボスAの範囲攻撃、最後のボスの「雑魚を呼ぶ」（11/28〜12/4 に足した。済み）", ""),
        ("3", "⚙ 設定画面の画面の揺れの強さ（音量は 8週目に前倒しで作った。W8-07）", ""),
        ("4", "手触りの仕上げ（エフェクトや音の追加）", ""),
        ("5", "🏹強化（ホームでの永続強化）", "UI担当のアイコン"),
    ], center_cols=(1,))
    s.para("絵が要るものは、絵の担当に余裕があるときだけ。")
    s.heading("テストのための準備")
    s.bullets([
        "保存データを消して初回状態に戻すデバッグ用の操作（キーの組み合わせ）",
        "好きなウェーブから始めるデバッグ用の操作（50ウェーブを毎回通しで遊ばないで済むように）",
        "好きな強化を取れるデバッグ用の操作（26枚の組み合わせと、武器3種との組み合わせを確かめるため）",
        "操作案内の絵は、3週目のテストに間に合うよう最小版を先に入れる",
        "デバッグ用の操作でも画面に文字を出さない",
    ])


def build_playtest(b):
    s = b.sheet("合格ライン", "合格ライン（毎週のプレイテスト）【提案】", SPEC + " §15",
                [11, 6, 12, 10, 10, 10, 10, 10, 30, 30, 12], has_inputs=True)
    s.heading("基準（説明を一切せずに初見の人に渡す）")
    s.table(["#", "基準", "", "", "", "", "", "", "いつから", "", ""], [
        ("1", "30秒以内に自分から動いて敵を倒せるか", "", "", "", "", "", "", "3週目"),
        ("2", "ウェーブ10のボスまで誰の助けもなく進めるか", "", "", "", "", "", "", "4週目（3週目はウェーブ5まで）"),
        ("3", "強化のカードを選んだあと、その効果を自分で言えるか", "", "", "", "", "", "", "3週目"),
        ("4", "武器を選ぶ画面で、3つの武器の違いを絵だけで想像できるか", "", "", "", "", "", "", "4週目"),
    ], center_cols=(1,))
    for r in range(s.row - 4, s.row):
        s.ws.merge_cells(start_row=r, start_column=2, end_row=r, end_column=8)
    s.bullets([
        "テスト中は観察する人も口を出さない。止まった場所と、その人が口にした言葉を記録する",
        "毎週まだ遊んだことのない人を探す。見つからない週は2回目の人で測り、「2回目」と書く",
        "観察と記録は、その週に手の空いている人が行う",
    ])
    s.heading("まとめ（数式）")
    sum_r = s.row
    s.table(["", "", "", "", "", "", "", "", "項目", "数", ""], [
        ("", "", "", "", "", "", "", "", "記録した人数（記入例を除く）", None),
        ("", "", "", "", "", "", "", "", "1 を満たした人", None),
        ("", "", "", "", "", "", "", "", "2 を満たした人", None),
        ("", "", "", "", "", "", "", "", "3 を満たした人", None),
        ("", "", "", "", "", "", "", "", "4 を満たした人", None),
    ])
    s.heading("記録（1人1行。○／× を書く。灰色の行は記入例）")
    example = ["2026/11/18", 3, "Dさん", "初回", 5, "○", "×", "○", "", "ウェーブ4の三発扇型で止まった", "「赤い線は何？」"]
    blank = [[None] * 11 for _ in range(30)]
    hr, first, last = s.table(["日付", "週", "遊んだ人", "初回／2回目", "到達ウェーブ", "基準1", "基準2", "基準3", "基準4", "止まった場所", "言葉"],
                              [example] + blank, input_cols=tuple(range(1, 12)), center_cols=(1, 2, 4, 5, 6, 7, 8, 9),
                              append=True)
    for col in range(1, 12):
        c = s.ws.cell(row=first, column=col)
        c.fill = fill(C_EXAMPLE)
        c.font = font(italic=True, color=C_GRAY)
    # 記入例を入力表から外す（引き継ぎは2行目から）
    b.inputs[-1].first = first + 1
    data = "{}:{}".format(first + 1, last)
    s.ws.cell(row=sum_r + 1, column=10, value="=COUNTA(C{}:C{})".format(first + 1, last))
    for i, col in enumerate("FGHI"):
        s.ws.cell(row=sum_r + 2 + i, column=10, value='=COUNTIF({0}{1}:{0}{2},"○")'.format(col, first + 1, last))
    add_list_validation(s.ws, ["○", "×", "—"], "F{}:I{}".format(first + 1, last))
    add_list_validation(s.ws, ["初回", "2回目"], "D{}:D{}".format(first + 1, last))


def build_open(b):
    s = b.sheet("未決定と任せること", "まだ決まっていないこと・作る人に任せること", SPEC + " §16・§18、" + WORLD + " §8・§9", [26, 40, 44])
    s.heading("まだ決まっていないこと【仮】（決まったら設計書と世界観の文書とこの仕様書を直す）")
    s.table(["項目", "今の扱い", "決めるときの注意"], [
        ("毒の属性の色と見た目", "決めない。仮の図形の色はプログラマーが選ぶ。アイコンは色が決まってから描く", "紫はレア、緑は回復と重なる"),
        ("ネタ系の強化の中身", "カードの枠だけ1つ取っておく。アイコンも描かない", "画面の見た目が変わるもの（文字の説明なしで伝わるもの）にする"),
        ("Unity のスプラッシュ画面", "出せない場合の扱いをチームで判断する", "文字ゼロ"),
        ("どの工数の対策を採るか", "工数_絵シートの「採用」", "2週目の終わりの見直しで決める"),
    ])
    s.heading("作る人に任せること（プログラマー）")
    s.bullets([
        "数値のバランス（HP、攻撃力、経験値の必要量、ウェーブごとの敵の数と組み合わせ、武器ごとの強さ）",
        "障害物のパターンの中身（進行フローのルールの範囲内で）",
        "強化と武器の組み合わせの細かい見え方（操作と武器・強化の範囲内で）",
        "エフェクトや効果音の細かい選び方",
        "コードの構成（技術方針の範囲内で）",
    ])
    s.heading("デザイナーに任せること")
    s.bullets([
        "線の有無、色の数、陰影、頭身などの絵柄（絵の方針シートの範囲内で）",
        "各キャラと敵の細かいデザイン（役割と「ひと目で分かる理由」を守る範囲で）",
        "コマ数の増減（増やすときは工数を見直す）",
        "描く順番（プログラムで使い始める順に合わせて入れ替えてよい）",
        "カードの枠と HUD の質感",
        "どの動きを絵で描き、どの動きをプログラムで出すかの線引き（プログラマーと相談）",
        "工数の対策をどれにするか",
    ])


def build_rules(b):
    s = b.sheet("開発ルール", "開発ルール（要約）", RULES + "、CLAUDE.md", [20, 76, 16])
    s.para("正本は docs/development-rules.md と CLAUDE.md。ここは要約。食い違ったら正本が正しい。", bold=True)
    s.heading("命名")
    s.table(["対象", "ルール", "詳しくは"], [
        ("名前の付け方", "世界観に依存させず、役割で付ける（弾は Projectile、追う敵は Chaser）", "§2"),
        ("名前空間", "PictoArcher.Core／PictoArcher.Game／PictoArcher.Editor／PictoArcher.Tests.EditMode／PictoArcher.Tests.PlayMode。フォルダで分けない", "§2"),
        ("型・メソッド・プロパティ・イベント", "PascalCase（FireTimer、Tick、Interval）。interface は I ＋ PascalCase（ITickable）", "§2"),
        ("private のフィールド", "_camelCase（_elapsed）。private は書かない（既定のまま）", "§2"),
        ("const と static readonly", "PascalCase（TotalWaves）", "§2"),
        ("ScriptableObject の調整値", "[SerializeField] の _camelCase と、読み取り専用のプロパティ（_moveSpeed／MoveSpeed）", "§2"),
        ("イベント", "過去形で On を付けない（Died、WaveCleared）。受けるメソッドは Handle ＋ イベント名（HandleDied）", "§2"),
        ("接尾辞", "Scene（SceneBase の子）／System（シーンが持つ処理）／View（プレハブに付く MonoBehaviour）／Definition（ScriptableObject）／Relay（Unity から来るものを受け取るだけ）／Extensions（拡張メソッド）／Id（種類の enum）", "§2"),
        ("継承", "骨組み（SceneBase、DefinitionAsset<T>）だけ。ほかのクラスはすべて sealed", "§2"),
        ("テスト", "<クラス名>Tests.cs。メソッドは PascalCase、条件と結果を _ で区切ってよい（NoTarget_DoesNotFire）", "§2"),
        ("アセット", "プレハブは役割の名前（Player、Projectile、Chaser）。データは種類ごとのフォルダ（Data/Player、Data/Enemies、Data/Waves、Data/Skills、Data/Obstacles）。プレハブ・絵・音も種類ごとのフォルダに入れ、直下に置かない", "§2"),
        ("ブランチ", "<プレフィックス>/t<Issue番号>-<短い英語>（例 feature/t12-weapon-select）。プレフィックスは feature/・fix/（bugfix/）・hotfix/・release/・refactor/・docs/", "§5"),
        ("Issue", "<作業順> [作業工程の ID] タスク名（例 05 [P2-02] 強化の仕組み。作業順は1本の通し番号。5週目までに終わったものは B-04 のような3人のころの番号のまま）", "§4"),
        ("コミット", "feat: / fix: / test: / docs: / chore: ＋ 英語の短い説明", "§6"),
    ])
    s.heading("設計の規則（8項目）")
    s.table(["項目", "ルール", "詳しくは"], [
        ("層と依存の向き", "Core（純粋な C#）← Game ← Editor。Core で使ってよい UnityEngine のものは数学の型だけ", "設計書 2026-11-14 §5.1"),
        ("実行順", "標準ライフサイクル（Update など）は Main だけ。Main → シーン（SceneBase）→ System の順に、ソースに書いた順で呼ぶ。Time. は Main だけ", "設計書 2026-11-14 §5.2"),
        ("Unity が直接呼ぶもの", "当たり判定は CollisionRelay2D、ボタンは UiButtonRelay が記録するだけ。処理は Tick の中。入力は Tick の中で読む", "設計書 2026-11-14 §5.3"),
        ("組み合わせで作る", "継承は骨組みだけ、ほかは sealed。敵は定義（ScriptableObject）と動く部品（普通の C#）の組み合わせ", "設計書 2026-11-14 §5.4"),
        ("データと状態を分ける", "ScriptableObject は読み取り専用。実行中に変わる値は、データから作った普通の C# のオブジェクトが持つ", "設計書 2026-11-14 §5.5"),
        ("やり取り", "参照は上から渡す。Find、Camera.main、シングルトン、static の書き換えられる値は禁止。下から上へはイベントか戻り値", "設計書 2026-11-14 §5.6"),
        ("名前とフォルダ", "上の命名の表のとおり。1ファイルに1つの型", "設計書 2026-11-14 §5.7"),
        ("今あるコード", "古い計画のコード（Update、OnTriggerEnter2D、static の EnemyRegistry、public のフィールド）は写さず読み替える", "設計書 2026-11-14 §5.8"),
    ])
    s.para("多くは ArchitectureGuardTests が自動で確かめる。例外を足すのは設計の変更なので、PR に理由を書く。お手本はスキル pictoarcher-coding-rules、落とし穴は docs/unity-pitfalls.md。")
    s.heading("構成（Unity の標準に合わせる）")
    s.bullets([
        "自分たちのものはすべて Assets/_Project の下。外部の素材は Assets/_Project/Art（取り込む前に文字がないか確かめる）",
        "ルールは Core（純粋な C#、テストする）、つなぎは Game（MonoBehaviour）、データは ScriptableObject",
        "数値はコードに書かず ScriptableObject の調整値にする",
        "Root.unity・Title.unity・Home.unity・Battle.unity・Result.unity・Pause.unity・Ranking.unity・Settings.unity は同時に2つのセッション（ワークツリー）で編集しない。シーンを触るタスクは1つずつ進め、部品の試しはプレハブと Scenes/Sandbox/Sandbox_<名前>.unity で行う",
        "Core のルールは先に EditMode テストを書いて失敗を確かめてから作る",
    ])
    s.heading("Issue・ブランチ・PR・マージ")
    s.table(["段階", "やること", "詳しくは"], [
        ("始める前", "gh で開いている Issue・PR・ブランチと git worktree list を見て、同じ作業をしているセッションがないか確かめる（Claude利用チェックリスト）", "§3"),
        ("Issue", "1タスク＝1 Issue。始める前に自分を担当（assignee）にする。ないときは Issue を作ってから始める", "§4"),
        ("ブランチ", "develop から切り、PR も develop 向け。1タスク＝1ブランチ。develop にも main にも直接コミットしない。main はリリースのときだけ develop から release/ のブランチで入れる", "§5"),
        ("下書きの PR", "ブランチを作ったらすぐ下書きの PR を開き、本文に Closes #<Issue> と触るファイルを書く", "§7"),
        ("PR を出す", "全テスト（NoTextGuardTests を含む）が通ってから「レビュー待ち」にする。PR テンプレートの項目を埋める", "§7"),
        ("レビュー", "プログラマー（山田）が差分を読み、task-reviewer か CodeRabbit のレビューを通す。指摘は直すか、直さない理由を PR に書く。Claude が書いたコードも人が読む", "§8"),
        ("マージ", "レビューを通したら、プログラマー（山田）が develop へマージする。マージのあとブランチを消し、Issue を gh issue close で閉じる（develop へのマージでは自動で閉じない）", "§8"),
        ("仕様の変更", "設計書（.md）と tools/spec/build_spec_xlsx.py を同じ PR で直し、.xlsx を作り直す", "§10"),
    ])


CHECKLIST = [
    ("始める前", "develop を最新にした", "git switch develop && git pull"),
    ("始める前", "開いている Issue を見て、同じ作業がないか確かめた", "gh issue list --state open"),
    ("始める前", "開いている PR（下書きを含む）を見て、同じファイルを触る PR がないか確かめた", "gh pr list --state open"),
    ("始める前", "同じ作業のブランチがないか確かめた", "git fetch --prune && git branch -r"),
    ("始める前", "同じ作業のワークツリー（ほかのセッション）がないか確かめた", "git worktree list"),
    ("始める前", "自分のタスクの Issue があり、自分が担当になっている（なければ作って自分を担当にした）", "gh issue edit <番号> --add-assignee @me"),
    ("始める前", "Issue のタイトルが「<作業順> [作業工程の ID] タスク名」になっている", "仕様書の作業工程シート"),
    ("始める前", "先に要るタスクがマージ済み", "作業工程シートの「先に要るもの」"),
    ("始める前", "develop から切り、ブランチ名が <プレフィックス>/t<Issue番号>-<短い英語>", "git switch -c feature/t12-weapon-select"),
    ("始める前", "下書きの PR を開き、Closes #<Issue> と触るファイルを書いた", "gh pr create --draft --base develop"),
    ("始める前", "Claude に CLAUDE.md と自分の Issue を読ませ、Issue に書いていない作業をしないよう伝えた", "CLAUDE.md「作業を始める前に」"),
    ("作業中", "1セッション＝1タスク。別のタスクに移るときは /clear してから", ""),
    ("作業中", "計画が要る作業は Plan Mode で計画を作り、自分で読んでから進めた", "Shift+Tab で Plan Mode"),
    ("作業中", "サブエージェントは2〜3体まで（log-triage、transcriber、task-reviewer）", ".claude/agents"),
    ("作業中", "Issue に書いていないファイル（ほかのタスクのプレハブ、Battle.unity など）を触っていない。直したいときは、直さずにそのタスクの Issue に書いた", ""),
    ("作業中", "仕様にないことを決めたら Issue に書いた（仕様書は設計書と同じ PR で直す。開発ルール §10）", ""),
    ("作業中", "Core は先にテストを書いて失敗を確かめてから作った", "tools/run-editmode-tests.sh"),
    ("作業中", "数値をコードに直接書いていない（ScriptableObject の調整値にした）", ""),
    ("PR を出す前", "全テストが通った（NoTextGuardTests を含む）", "tools/run-editmode-tests.sh"),
    ("PR を出す前", "develop を取り込んで、衝突がない（PR の向き先も develop）", "git merge origin/develop"),
    ("PR を出す前", "Claude が書いたコードを自分で全部読んだ", ""),
    ("PR を出す前", "画面と素材に文字がない。新しい素材は docs/assets-list.md に書いた", ""),
    ("PR を出す前", "PR テンプレートの項目を埋め、task-reviewer か CodeRabbit のレビューを通した", "gh pr ready"),
    ("マージのあと", "Issue を閉じた（develop へのマージでは自動で閉じない）", "gh issue close <番号>"),
    ("マージのあと", "ブランチを消した", "gh pr merge --delete-branch"),
    ("マージのあと", "かかった日数を Issue にコメントした（工数の実績に写す）", ""),
]


def build_checklist(b):
    s = b.sheet("Claude利用チェックリスト", "Claude を使うときのチェックリスト（重複作業の防止）", RULES + " §3、CLAUDE.md",
                [6, 14, 60, 40, 8], has_inputs=True)
    s.para("Claude と Codex のセッションやサブエージェントを同時に動かすので、同じタスクを2つのセッションが始めてしまう、同じファイルを別々に直す、ということが起きやすい。"
           "タスクを始めるたびにこの表を上から確かめる。同じ項目が PR テンプレートにもある。✓ 欄はその都度使い、作り直すと消える。")
    hr, first, last = s.table(["#", "時点", "確認すること", "コマンド・場所", "✓"],
                              [[i + 1, w, t, c, None] for i, (w, t, c) in enumerate(CHECKLIST)],
                              input_cols=(5,), center_cols=(1, 2, 5))
    add_list_validation(s.ws, ["✓"], "E{}:E{}".format(first, last))
    r = s.row
    s.cell(r, 3, "確かめた数", font=font(True), border=True)
    s.cell(r, 5, '=COUNTIF(E{}:E{},"✓")&"/"&COUNTA(A{}:A{})'.format(first, last, first, last), font=font(True), border=True, align=CENTER)
    s.row += 1
    s.heading("同じ作業が重なったとき")
    s.bullets([
        "先に始めたセッション（ブランチ・下書きの PR・ワークツリーがある方）が続ける。あとから気づいたセッションは手を止め、人に伝えて別のタスクに移る",
        "途中までのコードが役に立つなら、その差分を Issue に貼るか、先のブランチに PR を出す（develop には入れない）",
        "同じファイルを2つのセッションが直す必要があるときは、先に Issue で順番を決める。プレハブとシーンは同時に直さない",
    ])
    s.heading("Claude の動かし方（ハイブリッド運用）")
    s.table(["", "役", "使い方", "モデル", ""], [
        ("1", "メインのセッション", "1タスクの計画、判断、統合。Plan Mode で計画し、タスクが終わったら /clear", "既定", ""),
        ("2", "log-triage", "長いログやテスト結果（Logs/editmode-results.xml）から、失敗と原因だけを抜き出す", "haiku", ""),
        ("3", "transcriber", "計画にコードが全部書いてあるタスク（Core の小さな部品）を写して、テストして、コミットする", "haiku", ""),
        ("4", "task-reviewer", "1タスクが終わるごとに、仕様に合っているかとコードの質を見る", "sonnet", ""),
    ], center_cols=(1, 4))
    s.para("サブエージェントは同時に2〜3体まで。同じファイルを触るサブエージェントを同時に動かさない。")


def build_history(b):
    s = b.sheet("変更履歴", "変更履歴", None, [10, 14, 70, 16])
    s.table(["版", "日付", "変更", "書いた人"], [
        ("1.0", "2026-11-12", "初版。設計書 第3版、世界観 確定版、ロードマップ 第3版、計画1 を1冊にまとめ、スケジュール・作業工程・工数・チェックリストを足した", "C（Claude で作成）"),
        ("1.1", "2026-11-14", "ドット絵はキャラだけ（32×32）にし、カード・アイコン・ボタンは普通の2Dの UI の絵にした。カードは縦長。のちの iPad・iPhone への対応に備えて 9:16 で作ることと、UI の置き方（Canvas Scaler、画面の端を基準）を足した。ドット絵シートを絵の方針シートにした。ボスAのハッチを胸から背中にした。分担に名前を入れた。作業工程シートはタスク一覧を上に置き、固定を見出しの行までにした", "C（Claude で作成）"),
        ("1.2", "2026-11-14", "コーディング規則と実行順の土台（P1-00）を作業工程と開発ルールに足した", "C（Claude で作成）"),
        ("1.3", "2026-11-14", "ブランチ運用を変えた：作業は develop から切って develop へ PR を出し、main はリリースのときだけにした。ブランチ名を <プレフィックス>/t<Issue番号>-<短い英語> にした", "C（Claude で作成）"),
        ("1.4", "2026-11-14", "シーンを Root Scene 方式にした：消えない Root.unity（Main・RootScene・カメラ・EventSystem）の上に Home／Battle／Result を加算で入れ替え、Pause を重ねる。Boot を Root に、Run を Battle にした。Result と Pause のシーンを足した", "C（Claude で作成）"),
        ("1.5", "2026-11-14", "画面を縦長 9:16 にした（P2-00 のうち画面の部分を先に行った）：カメラの基準 270×480、Player Settings は 540×960 のウィンドウ、全画面は整数倍で拡大して黒い帯。エディタの ▶ は、Sandbox 以外のどのシーンを開いていても Root から始まるようにした", "C（Claude で作成）"),
        ("1.6", "2026-11-16", "クレジットは作らないことにした：フリー素材は表記の要らないもの（CC0、OFL のフォントなど）だけを使い、CC-BY など表記が要る素材は使わない", "C（Claude で作成）"),
        ("1.7", "2026-11-16", "4週目の始めにタスクを見直した：見た目の表の土台（V-01）、つなぎ目の約束（P1-11）、仮の敵の定義13種（P2-10）を足した。P2-00 は P1-00 だけを待つ。作業工程に作業順（Issue のタイトルの頭の A-01 など）と優先度を足した。4〜8週目を引き直した。削る順の1〜4をあと回しにし、アニメの組み込みの工数を減らした", "C（Claude で作成）"),
        ("1.8", "2026-11-28", "6週目からプログラマー1人（山田）の体制にした。仕様は変えず、削らない。作業工程の担当を「プログラマー」にし、作業順を1本の通し番号（01〜35）に振り直し、6〜8週目の開始週と終了週と優先度を引き直した。状態を GitHub に合わせた（P1-03、V-01、P1-11、P2-00、P3-03 は済み）。工数_プログラマーに6〜8週目の使える日（週5日×3週＝15人日）と残りの見積もりを足した。開発ルールとチェックリストを、レビューは task-reviewer か CodeRabbit、同時に動かすセッションどうしの重複を防ぐ形にした", "山田（Claude で作成）"),
        ("1.9", "2026-12-09", "作業工程の状態を GitHub の Issue と PR に合わせた（8週目の始めまでに済んだタスクを「済み」に、W8-03 は PR確認中、W8-02・P4-11・P5-03 は作業中）。あとから差し込んだタスクの作業順（33a 難易度の調整、34b アイコンの統一、35a 最終テスト）を作業順の列に出し、P4-11・P5-03・W8-02 に Issue を書いた", "山田（Claude で作成）"),
        ("1.10", "2026-12-09", "難易度の調整の第2案（P4-11、#115）：時間制限型の時間切れを即死から大きなダメージにした（未決定の項目から外した）。2周目（26〜50）のふつうの敵の攻撃力をウェーブごとに上げ、最後のボスの HP をボスA（40）の2倍以上にした（どれも調整値）", "山田（Claude で作成）"),
        ("1.11", "2026-12-10", "難易度の調整の第3案（P4-11、#121）：段階の秒数をウェーブが進むほど短くした（6秒から50で3秒）。30 から敵の HP をウェーブごとに上乗せし、中ボス・ボスにも掛けるようにした（どれも調整値）", "山田（Claude で作成）"),
        ("1.12", "2026-12-10", "8週目の仕上げのタスク W8-04〜W8-08（作業順 34f〜34j）を足した。保存にランキング（この PC だけの上位10件）、プレイの統計、音量を足し、保存ファイルの版を 3 にした（W8-04、#123）", "山田（Claude で作成）"),
        ("1.13", "2026-12-10", "タイトル画面（W8-05、#124）：起動するたびにタイトル（文字のないロゴと ▶）を出し、どこを押してもホームへ。ゲームの名前をピクトガンマン（Product Name は Pictogunman）にした。シーンに Title を足した", "山田（Claude で作成）"),
        ("1.14", "2026-12-10", "ランキング画面（W8-06、#125）：ホームの左上の 🏆 で重ねて開く。上位10件を 🥇🥈🥉／順位、🏆 ⏱ 時間か 23/50、武器の絵で並べ、下に統計（▶ 🏆 💀 ⏱）を出す。シーンに Ranking を足した", "山田（Claude で作成）"),
        ("1.15", "2026-12-10", "⚙ 設定画面（W8-07、#126）：ホームの右上と一時停止の ⚙ で重ねて開く。曲と効果音の音量を − ＋ で 0〜10 の段階で変え、閉じたときに保存する。一時停止メニューの 🔊 は ⚙ に替えた。シーンに Settings を足した", "山田（Claude で作成）"),
        ("1.16", "2026-12-10", "UI の見直し（W8-08、#127）：全画面を撮って直した。戦闘の ⏸ ボタンと HUD の武器の絵が出ていなかったのを直し、一時停止とカード選びの暗幕を濃くし、武器選びの板で下のホームの ▶ が透けないようにした。文字ゼロのルールに例外を足し、タイトル画面のゲームの名前（PICTO / GUNMAN）だけは文字を使ってよいことにして、タイトル画面を組み直した（上に名前、真ん中に人の絵、下に ▶、暗い地の背景）", "山田（Claude で作成）"),
        ("1.17", "2026-12-11", "強化のアイコンの差し替え（W8-09、#133）：26枚を、Unity Asset Store の無料の素材（Rasterloom「60 Free Game UI Icons」の白い線の絵）を元に組み立て直した（意味の色を塗り、同じ太さの線の矢印などを足す）。強化シートの「アイコンの絵」の列を新しい絵に合わせた。Asset Store の無料の素材で表記の要らないものは使ってよいことにした（素材のファイルそのものはリポジトリに入れない）", "山田（Claude で作成）"),
        ("1.18", "2026-12-11", "作業工程の状態を GitHub の Issue と PR に合わせた（W8-04〜W8-09 の6件は PR をマージして「済み」に、P4-11 は第3案 #121 を Issue の列に足して「済み」に、P5-03 も「済み」に）", "山田（Claude で作成）"),
        ("1.19", "2026-12-11", "レーザーの貫通（W8-02、#137）：レーザーは、ピアッシングを取るまで最初に当たった敵で止まり、その1体だけに当たる。取ると近い順に「すり抜けの数＋1」体まで貫き、上限まで当たったら最後の敵で止まる（今のカードは 99）。レーザーでもピアッシングがカードの候補に出る。操作と武器・強化シートの記述を合わせた", "山田（Claude で作成）"),
        ("1.20", "2026-12-12", "Windows と Mac のビルド（W8-03、#25）：Mac 版で Title → Home → 戦い → ⏸ と全画面を操作して確かめ、Windows 版はこの Mac で作れることを確かめた。作業工程のメモを合わせた（仕様は変えていない）", "山田（Claude で作成）"),
        ("1.21", "2026-12-12", "タイトルとホームの背景と演出（W8-10、#143）：タイトルとホームに同じ背景を置いた。暗い地の上を、ピクトグラムの人とロボットの影が2段で右へ歩き、白い粒が漂う。画面に入ると黒から明るくなり、ロゴやボタンが下から順に出る。タイトルの人のロゴはゆっくり揺れてときどき脈打ち、ホームのボタンは押すと縮んで戻る。作業工程に W8-10 を足した", "山田（Claude で作成）"),
        ("1.22", "2026-12-18", "古い記述を今の実装に合わせた（#149）：あと回しにしたと書いていたボスAの範囲攻撃・最後のボスの雑魚呼び・マルチショット・エネミーバウンド・死亡時の爆発は作ってあるので、削る順・足す候補・工数・P4-01・P4-04・P4-05 のメモを直した（残るのはネタ系の強化だけ。中身が決まっていない）。作業工程の状態を GitHub に合わせた（W8-01・W8-10 は済み、W8-03 は Windows の PC での確認が残るので作業中）。絵が間に合わないときはフリー素材（CC0）を塗り替えて出すことを削る順に書き、プレイヤー（P5-04、#34）と仮の図形のままだった敵5体（P5-05、#148）をフリー素材の絵にした", "山田（Claude で作成）"),
        ("1.23", "2026-12-19", "ホームで武器を選ぶ（#153）：山田さんのプレイテストでの指摘で、▶ のあとに出していた武器を選ぶ画面をやめ、ホームの中に武器3つを並べた。押した武器に印を付け、その上の枠で攻撃をループで見せる（枠は戦いの画面を縦長のまま縮めたもので、同じ床と壁・同じ大きさのキャラ。下にプレイヤー、上に的の敵。銃は弾が当たって消え、レーザーは敵で止まる光線、ランチャーは当たった所で爆発。値は戦いと同じ武器の定義）。▶ で選んだ武器のままプレイが始まる。初回から3つを選べる（チュートリアルは選んだ武器で遊ぶ）ことを実装に合わせて書いた。画面の流れ・画面の一覧・画面の図・保存・絵の一覧を直した", "山田（Claude で作成）"),
        ("1.24", "2026-12-21", "バトル中の HUD の作り直し（W8-12、#160）：12/20 のプレイテストの指摘で、HUD を左上にまとめた（1段目にコイン、2段目に ★n と細い経験値バー、3段目から武器と強化の絵の一覧）。下の HP バーと数字、上のウェーブの番号をやめ、HP は頭上のバーだけにして数字を消し、減ったあと少し残って追いかける白い帯を足した。⏸ を小さくし、ボスの HP バーを下の真ん中へ移した。強化のマスの下地と縁を分類の色（回復・強さ・弾の数・弾の性質・属性・追加の攻撃・特別の7つ）で塗り分けた。作業工程に W8-12 を足した", "山田（Claude で作成）"),
        ("1.25", "2026-12-22", "ウェーブ50のあとのエンドレスモード（W8-14、#162）：12/20 のプレイテストの指摘で、50 をクリアしても止まらずに休みのあと 51 から続けるようにした。51 からはウェーブ 26〜50 の組をくり返し、敵の HP と攻撃の倍率と段階の数はウェーブの番号のまま伸び、照明は最後の段階のまま。50 を倒した時間をクリアタイムとし、エンドレスで倒れたらクリアとして終わる（結果の画面に ∞ と到達ウェーブ）。50 のクリアのあとに ⏸ の 🏠 か ↻ でやめたら、そこで終えたことにして結果へ。ウェーブの始まりの大きな表示は 51 から分母を出さない。ホームの最高記録とランキングにも ∞ と到達ウェーブを出し、ランキングは到達ウェーブの多い順にした。保存の形は変えず（版3）、クリアした記録の到達ウェーブの上限 50 を外した。作業工程に W8-14 を足した", "山田（Claude で作成）"),
        (VERSION, BUILT, "戦いの背景と障害物をサイバーパンク風に（W8-16、#164）：世界観の舞台をネオンの街の地下のロボット工場にした。床・壁・障害物を Industrial Tileset - Free の工場のタイルに替え、床の縁と障害物の上の縁に青緑のネオンの線を描いた。照明は画面全体の1つのままで、部分的な明かりは出さない。作業工程に W8-16 を足した", "山田（Claude で作成）"),
    ])


# ---------------------------------------------------------------- 引き継ぎ


def read_previous(path):
    """前の .xlsx から黄色のセルの値を読む。{(シート, 鍵, 列): 値} と {シート: [行の値]}"""
    if not os.path.exists(path):
        return {}
    try:
        wb = load_workbook(path)
    except Exception as e:  # 壊れていたら引き継がない
        print("前の .xlsx を読めなかったので、書き込みは引き継がない: {}".format(e), file=sys.stderr)
        return {}
    return wb


def carry_over(book, old_wb):
    if not old_wb:
        return 0
    count = 0
    # スケジュールの開始日などの単独の入力セル。label を付けたものは、前の .xlsx の
    # 同じ番地の項目名が同じときだけ引き継ぐ（表の位置が変わった古い版の値を拾わない）
    for entry in getattr(book, "input_cells", []):
        sheet, ref = entry[0], entry[1]
        label = entry[2] if len(entry) > 2 else None
        if sheet in old_wb.sheetnames:
            if label and old_wb[sheet][label].value != book.wb[sheet][label].value:
                continue
            v = old_wb[sheet][ref].value
            if v is not None:
                book.wb[sheet][ref].value = v
                count += 1
    for t in book.inputs:
        if t.sheet not in old_wb.sheetnames:
            continue
        old = old_wb[t.sheet]
        new = book.wb[t.sheet]
        headers = {new.cell(row=t.header_row, column=c).value: c for c in t.input_cols}
        # 前の .xlsx で、同じ見出しの行を探す
        old_hr = None
        key_header = new.cell(row=t.header_row, column=t.key_col).value if t.key_col else None
        probe = list(headers)[0]
        for r in range(1, old.max_row + 1):
            vals = [old.cell(row=r, column=c).value for c in range(1, old.max_column + 1)]
            if probe in vals and (key_header is None or key_header in vals):
                old_hr = r
                old_cols = {v: i + 1 for i, v in enumerate(vals) if v is not None}
                break
        if old_hr is None:
            continue
        if t.append:
            # 記入例の次の行から順に写す
            dst = t.first
            for r in range(old_hr + 2, old.max_row + 1):
                vals = {h: old.cell(row=r, column=old_cols[h]).value for h in headers if h in old_cols}
                if all(v is None for v in vals.values()):
                    continue
                if dst > t.last:
                    break
                for h, c in headers.items():
                    if h in vals and vals[h] is not None:
                        new.cell(row=dst, column=c).value = vals[h]
                        count += 1
                dst += 1
            continue
        old_key_col = old_cols.get(key_header)
        if old_key_col is None:
            continue
        old_rows = {}
        r = old_hr + 1
        while r <= old.max_row:
            k = old.cell(row=r, column=old_key_col).value
            if k is not None:
                old_rows.setdefault(k, r)
            r += 1
        for r in range(t.first, t.last + 1):
            k = new.cell(row=r, column=t.key_col).value
            if k not in old_rows:
                continue
            for h, c in headers.items():
                if h not in old_cols:
                    continue
                v = old.cell(row=old_rows[k], column=old_cols[h]).value
                if v is not None and v != new.cell(row=r, column=c).value:
                    new.cell(row=r, column=c).value = v
                    count += 1
    return count


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--fresh", action="store_true", help="黄色のセルの書き込みを引き継がない")
    parser.add_argument("--out", default=OUT)
    args = parser.parse_args()

    b = Book()
    build_cover(b)
    build_overview(b)
    build_controls(b)
    build_no_text(b)
    build_flow(b)
    build_waves(b)
    build_tutorial(b)
    build_enemies(b)
    build_skills(b)
    build_screens(b)
    build_layouts(b)
    build_art(b)
    build_world(b)
    build_tech(b)
    build_roles(b)
    build_prog_effort(b)
    build_art_effort(b)
    build_schedule(b)
    build_tasks(b)
    build_cuts(b)
    build_playtest(b)
    build_open(b)
    build_rules(b)
    build_checklist(b)
    build_history(b)

    names = [s.name for s in b.sheets]
    missing = [n for n, _, _ in SHEET_INDEX if n not in names]
    if missing:
        raise SystemExit("表紙の一覧にあるのに作っていないシート: {}".format(missing))

    for ws in b.wb.worksheets:
        ws.sheet_properties.pageSetUpPr.fitToPage = True
        ws.page_setup.orientation = "landscape"
        ws.page_setup.fitToWidth = 1
        ws.page_setup.fitToHeight = 0
    b.wb.calculation.fullCalcOnLoad = True

    carried = 0
    if not args.fresh:
        carried = carry_over(b, read_previous(args.out))
    os.makedirs(os.path.dirname(args.out), exist_ok=True)
    b.wb.save(args.out)
    print("書き出した: {}（シート {} 枚、引き継いだ値 {} 個）".format(os.path.relpath(args.out, ROOT), len(names), carried))


if __name__ == "__main__":
    main()
