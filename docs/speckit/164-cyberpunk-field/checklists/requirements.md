# Specification Quality Checklist: 戦いの背景と障害物をサイバーパンク風にする

**Purpose**: 計画（plan）へ進む前に、仕様が十分でまちがいないかを確かめる
**Created**: 2026-12-20
**Feature**: [spec.md](../spec.md)

## Content Quality

- [x] 作り方（言語・部品・API）に踏み込んでいない（今の形の説明として既存のファイル名は書いた）
- [x] 遊び手にとっての価値と、指摘への答えに絞っている
- [x] 必須の節（User Scenarios・Requirements・Success Criteria）がそろっている

## Requirement Completeness

- [x] [NEEDS CLARIFICATION] が残っていない（12/21 にすべて決めた）
- [x] 要件は確かめられる形で書いてある
- [x] 終わりの条件（Success Criteria）は測れる
- [x] 受け入れのシナリオがある
- [x] 端の場合（Edge Cases）を挙げた
- [x] 範囲（含むもの・含まないもの）を書いた
- [x] 前提（Assumptions）を書いた

## Constitution Check

- [ ] 画面・世界観の決まり：確定した世界観は SF（宇宙ステーション）。②を選ぶと世界観の変更（FR-001・FR-007）
- [ ] II 色の意味：ネオンの色が5色に見えないか（FR-004）。世界観の「部分的な明かりは出さない」ともぶつかりうる
- [x] I 文字なし：素材の文字を確かめる（FR-003）

## Feature Readiness

- [ ] すべての要件に受け入れの条件がある（NEEDS CLARIFICATION が決まってから）
- [x] 主な流れはユーザーストーリーで押さえた
- [ ] Issue の本文を spec に合わせて直した（spec.md の「Issue との照らし合わせ」）

## Notes

- 決まっていない点は spec.md の [NEEDS CLARIFICATION] と「Issue との照らし合わせ」を見る
- 決まったら `/speckit-clarify` で spec に書き込み、そのあと `/speckit-plan` へ進む
