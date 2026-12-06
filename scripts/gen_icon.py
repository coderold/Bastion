from PIL import Image, ImageDraw, ImageFont

SIZE = 128
img = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
draw = ImageDraw.Draw(img)

def rounded_rect(draw, xy, radius, fill):
    x0, y0, x1, y1 = xy
    draw.rectangle([x0 + radius, y0, x1 - radius, y1], fill=fill)
    draw.rectangle([x0, y0 + radius, x1, y1 - radius], fill=fill)
    draw.ellipse([x0, y0, x0 + radius*2, y0 + radius*2], fill=fill)
    draw.ellipse([x1 - radius*2, y0, x1, y0 + radius*2], fill=fill)
    draw.ellipse([x0, y1 - radius*2, x0 + radius*2, y1], fill=fill)
    draw.ellipse([x1 - radius*2, y1 - radius*2, x1, y1], fill=fill)

# Dark navy background
rounded_rect(draw, [0, 0, SIZE-1, SIZE-1], 18, (15, 23, 42))

cx, cy = SIZE // 2, SIZE // 2 - 4
sw, sh = 56, 62

# Shield body
shield_pts = [
    (cx,              cy - sh//2 + 4),
    (cx + sw//2,      cy - sh//2 + 4),
    (cx + sw//2,      cy + 4),
    (cx,              cy + sh//2 + 4),
    (cx - sw//2,      cy + 4),
    (cx - sw//2,      cy - sh//2 + 4),
]
draw.polygon(shield_pts, fill=(37, 99, 235))

# Inner highlight
inner_pts = [
    (cx,              cy - sh//2 + 10),
    (cx + sw//2 - 7,  cy - sh//2 + 10),
    (cx + sw//2 - 7,  cy + 2),
    (cx,              cy + sh//2 - 4),
    (cx - sw//2 + 7,  cy + 2),
    (cx - sw//2 + 7,  cy - sh//2 + 10),
]
draw.polygon(inner_pts, fill=(59, 130, 246))

# White B
try:
    font = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf", 34)
except Exception:
    font = ImageFont.load_default()

text = "B"
bbox = draw.textbbox((0, 0), text, font=font)
tw = bbox[2] - bbox[0]
th = bbox[3] - bbox[1]
tx = cx - tw // 2 - bbox[0]
ty = cy - th // 2 - bbox[1] - 2
draw.text((tx, ty), text, font=font, fill=(255, 255, 255))

out = "/home/matthew/Bastion/Packages/com.coderold.bastion/package-icon.png"
img.save(out)
print("saved:", out, img.size)
