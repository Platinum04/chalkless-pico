# Agbada and Dashiki: measurement table for owner review

Written 2026-12-16. Nothing in the app changes until the owner approves this page. Every value below goes into data marked `needsTailorReview: true`, and both styles keep the "sew a toile first" warning.

## Where the numbers come from

There is no published standard chart for either garment. I combined three kinds of source and say which one each value comes from.

- **[S1] Nigerian tailoring tutorials for agbada.** [IBK Stitches](https://ibkstitches.wordpress.com/2020/05/13/how-to-cut-and-sew-male-female-agbada/) and [The Q Effectz](https://theqeffectz.wordpress.com/2017/02/04/how-to-make-agbada-for-men/) describe the same method: one big piece folded at the shoulder and again down the centre, cut as a quarter.
- **[S2] Dashiki tutorials.** [indietutes](http://indietutes.blogspot.com/2009/01/dashiki.html) gives the only formula (body = (chest + 10 in) / 4, armhole = 0.75 × upper arm). [Our Everyday Life](https://oureverydaylife.com/instructions-for-sewing-a-dashiki-12266721.html) adds a 1.25 cm (½ in) seam and the optional side slits. [The Q Effectz](https://theqeffectz.wordpress.com/2017/02/20/how-to-make-a-danshiki-shirt-for-beginners/) confirms cutting on the fold.
- **[S3] Standard body sizes.** EN 13402-3 steps men's chest in 4 cm (96, 100, 104, 108). The full tables are paywalled, so for the default client I reuse the measurements already in the app for Buba, which the owner has reviewed: neck 40, shoulder 46, chest 100, upper arm 36, hip 104 cm.
- **[A] My assumption.** Marked wherever a value is my estimate and needs the owner's eye.

## What is wrong with today's draft

Both styles share one rough tunic recipe (`TailoringRecipes.Tunic`).

- **Agbada today:** two mirrored fronts, two mirrored backs and four flat rectangle "wings". A real agbada is one wide piece with no centre seams and no added wings. The wide sleeves come from the width of the piece itself.
- **Dashiki today:** two mirrored fronts and two mirrored backs, so it has a centre seam down the front and back. Every source cuts the dashiki on the fold with no centre seam, and the sleeve is cut in one with the body.

## Agbada (new draft)

**How it is cut [S1].** One piece of cloth, folded once at the shoulder line and once down the centre, so the tailor cuts a quarter through four layers. The head goes through the neck opening. The sides stay open above the elbow line, and that opening is the "sleeve".

| Measurement | Default | Min | Max | Source |
| --- | --- | --- | --- | --- |
| Neck | 40 | 28 | 56 | S3 |
| Chest | 100 | 76 | 150 | S3 |
| Neck to wrist (half width) | 84 | 60 | 105 | S1 says neck to hand. 84 = half shoulder 23 + arm 61 [A] |
| Neck to elbow | 52 | 38 | 65 | S1 [A for the default] |
| Length, shoulder to ankle | 140 | 100 | 160 | S1 (calf to ankle). Same default as today |
| Front neck drop | 8 | 5 | 20 | S1: 3 in (7.5 cm) "standard", rounded to 8 because the form takes whole cm; up to 20 cm gives the keyhole |

**Drafting rules, in cm, on the quarter (centre fold on the left, shoulder fold at the top):**

| Rule | Value | Source |
| --- | --- | --- |
| Quarter width | neck to wrist | S1 |
| Quarter length | length | S1 |
| Neck width from the centre | neck / 6 | S1 gives 2¾ in for a 34 in chest. neck / 6 is the same rule Buba already uses, and gives 6.7 cm for neck 40 [A] |
| Front neck depth | front neck drop (default 7.5) | S1 |
| Back neck depth | 2.5 | S1 (1 in) |
| Side join | from the hem, at neck to elbow from the centre, sewn 12.5 cm upward | S1 (5 in). This is the part I am least sure I read right [A] |
| Seam and hem allowance | 1.5 cm sides, 3 cm hem | [A] Same as the other styles in the app |

**Steps in the guide:** Fold twice, Measure, Back neckline, Front neckline, Side and arm opening, Hem.

**Things to know:**
- Full width is about 168 cm for the default client, wider than most cloth. Tailors join a strip at each side. The app will show the quarter on the fold and say the cloth must be at least half the full width on the double fold. This is a note on screen, not a change to the pattern [A].
- The pocket and the embroidery panel are not in either source with numbers. I will show the embroidery area as a marked outline around the neck (not a cut), 10 cm deep, and leave the pocket out until the owner gives a size [A].
- S1 lists "neck to leg" in one place and "shoulder to beyond the knee" in another. I took shoulder to ankle, which matches the long agbada in the demo video [A].

## Dashiki (new draft)

**How it is cut [S2].** Front and back are separate pieces, each cut on the fold, with the sleeve cut in one with the body (a kimono sleeve). The neckline gets a facing with a short front slit.

| Measurement | Default | Min | Max | Source |
| --- | --- | --- | --- | --- |
| Neck | 40 | 28 | 56 | S3 |
| Chest | 100 | 76 | 150 | S3 |
| Upper arm | 36 | 22 | 56 | S3 (Buba's round sleeve) |
| Neck to sleeve end | 45 | 30 | 80 | S2 "arm length from the neck". 45 is a short sleeve to just above the elbow [A] |
| Length, back neck to hem | 74 | 50 | 100 | Today's default, top of the hip per S2 |
| Front slit depth | 12 | 8 | 20 | S2 says "about 3 in" for the yoke. 12 is today's V depth [A] |

**Drafting rules, in cm, on the half (fold on the left):**

| Rule | Value | Source |
| --- | --- | --- |
| Body half width | (chest + 25) / 4 | S2 (chest + 10 in) / 4 |
| Sleeve end height on each piece | 0.75 × upper arm | S2. Front and back together give an opening of 1.5 × upper arm. One reader found 0.75 too roomy, so the owner may want 0.65 [A] |
| Underarm point | where body width meets the sleeve, eased with a 5 cm curve | S2 says a gentle curve [A for 5 cm] |
| Side shape | straight down to the hem, a slight A-line of 2 cm | S2 [A for 2 cm] |
| Neck width from the centre | neck / 6 | Same as Buba [A] |
| Front neck depth | neck / 6 + 1 | Round neck, slightly lower in front [A] |
| Back neck depth | 2 | [A] |
| Neck facing | 4 cm deep, same curve | S2 (1½ in) |
| Optional side slits | 10 cm from the hem, marked only | S2 [A for 10 cm] |
| Seam allowance | 1.25 cm sides and sleeves, 2.5 cm hem | S2 (½ in seams) [A for the hem] |

**Steps in the guide:** Fold, Measure, Back neckline, Front neckline and slit, Sleeve and underarm, Side seam, Hem.

## Notches and labels for both

- Notch at the shoulder point on each piece, and at the underarm on the dashiki, so front and back match when sewing.
- Each piece labelled flat on the cloth: "Agbada, cut 1 on double fold" and "Dashiki front, cut 1 on fold" / "Dashiki back, cut 1 on fold".

## What happens to the tests

- Buba and the other 13 styles: unchanged, golden snapshots stay as they are.
- Agbada and Dashiki: their golden snapshots will change. I will show the owner a before and after preview of each and re-record them only after the owner says yes.
- New EditMode tests: the quarter and half widths match the formulas above, the neck stays smaller than the body, and impossible inputs are flagged (for example, neck to elbow longer than neck to wrist, or a slit deeper than half the length).

## Corrections made while drafting (2026-12-16)

- **Dashiki sleeve end.** The first version of this page said "0.75 × upper arm / 2". That would make the sleeve opening 27 cm round for a 36 cm arm, which cannot fit. The source puts 0.75 × upper arm on each piece, so the opening is 54 cm round. The draft uses the source value.
- **Agbada front neck drop.** The form takes whole centimetres, so 7.5 became 8.
- **Agbada on the table.** The quarter is 86 cm deep with its allowance, deeper than the 80 cm stand-in cloth. Set the fabric to 150 × 90 cm in Setup to show it. Everything else still fits the stand-in.
- **Shoulder notches.** Neither draft has a shoulder seam to notch: the agbada shoulder is a fold, and the dashiki has no shoulder measurement. The notches are at the agbada elbow marks and at the dashiki underarm and side slit instead.

## What I need from the owner

1. Agree to one piece on a double fold for the agbada and fold-cut front and back for the dashiki.
2. Check the defaults marked [A], especially neck to wrist 84, neck to elbow 52 and sleeve end 45.
3. Pick the dashiki armhole factor: 0.75 from the source, or 0.65.
4. Tell me how the side join of the agbada should really be sewn, if the 12.5 cm reading is wrong.
5. A pocket size for the agbada, or leave it out for now.
