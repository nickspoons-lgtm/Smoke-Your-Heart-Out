"""Train a small local metal-detail model and bake XY relief and roughness into RGB."""
from pathlib import Path
import argparse
import numpy as np
from PIL import Image
import torch
from torch import nn

parser = argparse.ArgumentParser()
parser.add_argument("--steel", action="store_true", help="Generate brushed steel for the inline press")
steel = parser.parse_args().steel
torch.set_num_threads(4)
torch.manual_seed(87)
root = Path(__file__).resolve().parents[2] / "Assets/Resources/Textures/Generated"

def pixels(path):
    data = np.array(Image.open(path).convert("RGB"), dtype=np.float32)
    return torch.from_numpy(data).permute(2, 0, 1)

def source(path):
    gray = pixels(path).mean(0, keepdim=True)
    return (gray - gray.mean()) / gray.std().clamp_min(1)

examples = []
for name in ("equipment_enamel", "corrugated_metal"):
    folder = root / name
    normals = pixels(folder / f"{name}_normal.png")[:2]
    roughness = pixels(folder / f"{name}_roughness.png")[:1]
    target = torch.cat([normals, roughness])
    target = (target - target.mean((1, 2), keepdim=True)) / torch.tensor([14., 14., 6.])[:, None, None]
    examples.append((source(folder / f"{name}_source.png"), target))

model = nn.Sequential(nn.Conv2d(1, 16, 5, padding=2, padding_mode="circular"), nn.SiLU(),
                      nn.Conv2d(16, 16, 5, padding=2, padding_mode="circular"), nn.SiLU(),
                      nn.Conv2d(16, 3, 3, padding=1, padding_mode="circular"))
opt = torch.optim.AdamW(model.parameters(), lr=.004)
for step in range(520):
    batch = []
    for i in range(8):
        y, x = torch.randint(0, 748, (1,)).item(), torch.randint(0, 966, (1,)).item()
        batch.append([a[:, y:y+56, x:x+56] for a in examples[i % 2]])
    inputs, target = [torch.stack(v) for v in zip(*batch)]
    loss = (model(inputs) - target)[:, :, 5:-5, 5:-5].square().mean()
    opt.zero_grad()
    loss.backward()
    opt.step()

with torch.no_grad():
    for src, tgt in examples:
        residual = model(src[:, 820:])[:, 6:-6] - tgt[:, 826:-6]
        print("Holdout MSE per channel", residual.square().mean((1,2)), "flat", tgt[:,826:-6].square().mean((1,2)))
    detail = model(source(root / ("OrchardSteel.png" if steel else "RollerBrass.png")))
    detail -= detail.mean((1, 2), keepdim=True)
    detail /= detail.std((1, 2), keepdim=True).clamp_min(.12)
    packed = (127.5 + 36 * detail).round().clamp(0,255).byte().permute(1,2,0)
    Image.fromarray(packed.numpy()).save(root / ("Die_relief.png" if steel else "Mill_relief.png"))
