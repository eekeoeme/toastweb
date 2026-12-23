"""Original static theme artwork and instrumental music for ToastWeb.

Run with Python, Pillow and NumPy from the source directory only to regenerate
assets. The normal Windows build uses the bundled files and needs no Python.
Use --icon PATH to supply the original transparent toast artwork.
"""
from pathlib import Path
import argparse, math, wave
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parent
ART = ROOT / 'art'
MUSIC = ROOT / 'music'
ART.mkdir(exist_ok=True)
MUSIC.mkdir(exist_ok=True)
W, H = 1280, 800
rng = np.random.default_rng(1353)
y, x = np.mgrid[0:H, 0:W]

def backdrop(colors):
    stops = np.linspace(0, H - 1, len(colors))
    arr = np.stack([np.interp(y, stops, [c[channel] for c in colors]) for channel in range(3)], -1)
    return Image.fromarray(np.uint8(arr), 'RGB')

def glow(im, cx, cy, rx, ry, color, amount):
    alpha = amount * np.exp(-((x-cx)/rx)**2-((y-cy)/ry)**2)
    arr = np.array(im, dtype=np.float32)
    return Image.fromarray(np.uint8(np.clip(arr*(1-alpha[...,None])+np.array(color)*alpha[...,None],0,255)))

def save(im, name):
    im.convert('RGB').save(ART/(name+'.jpg'), quality=88, optimize=True)

def scenery():
    # A hand-composed indigo night with a crescent and distant hills.
    night = glow(backdrop([(9,15,38),(23,32,69),(49,55,95)]), 840,450,500,230,(83,75,138),.36)
    d = ImageDraw.Draw(night, 'RGBA')
    for _ in range(220):
        sx,sy=int(rng.integers(8,W-8)),int(rng.integers(8,600))
        size=float(rng.choice([.55,.8,1.2,1.8],p=[.38,.38,.19,.05]))
        d.ellipse((sx-size,sy-size,sx+size,sy+size),fill=(223,235,255,int(rng.integers(65,210))))
    d.ellipse((985,78,1091,184),fill=(236,232,213,245))
    d.ellipse((1014,61,1110,158),fill=(14,22,47,255))
    for i,(base,col) in enumerate([(690,(24,30,59)),(745,(13,22,44)),(785,(9,17,34))]):
        points=[(0,H)]
        for px in range(0,W+1,16): points.append((px,int(base-38*math.sin(px/(145+i*40)+i)-19*math.sin(px/65+i*2))))
        points.extend([(W,H)])
        d.polygon(points,fill=col)
    save(night,'night')
    # Daylight, soft layered cumulus and a low pale horizon.
    day=backdrop([(92,163,224),(163,210,245),(237,246,253)])
    day=glow(day,1100,100,210,210,(255,247,211),.77)
    mask=Image.new('L',(W,H)); cd=ImageDraw.Draw(mask)
    for cx,cy,scale in [(135,195,1.08),(1160,345,1.15),(375,660,1.55),(1030,675,.97),(675,122,.62)]:
        cd.ellipse((cx-160*scale,cy-10*scale,cx+166*scale,cy+54*scale),fill=205)
        for ox,oy,rx,ry in [(-102,-4,62,37),(-43,-23,70,53),(19,-38,77,64),(85,-14,56,44),(132,11,42,20)]:
            cd.ellipse((cx+(ox-rx)*scale,cy+(oy-ry)*scale,cx+(ox+rx)*scale,cy+(oy+ry)*scale),fill=232)
    clouds=Image.new('RGBA',(W,H),(247,252,255,255))
    clouds.putalpha(mask.filter(ImageFilter.GaussianBlur(14)))
    day=Image.alpha_composite(day.convert('RGBA'),clouds)
    save(day,'day')
    # An original, stylised liminal office hall with warm fluorescent light.
    hall=backdrop([(115,108,69),(181,163,93),(116,104,65)])
    d=ImageDraw.Draw(hall)
    vp=(715,358)
    d.polygon([(0,0),(W,0),(970,226),vp,(315,226)],fill=(145,137,92))
    d.polygon([(0,0),(315,226),vp,(315,600),(0,H)],fill=(169,147,82))
    d.polygon([(W,0),(970,226),vp,(958,600),(W,H)],fill=(194,174,101))
    d.polygon([(0,H),(315,600),vp,(958,600),(W,H)],fill=(108,97,64))
    d.polygon([(315,226),(970,226),(958,600),(315,600)],fill=(182,161,90))
    d.polygon([(646,280),(803,280),(803,545),(646,545)],fill=(110,103,65))
    d.polygon([(669,297),(781,297),(781,528),(669,528)],fill=(73,72,48))
    d.polygon([(81,110),(258,241),(258,619),(81,744)],fill=(118,110,65))
    d.polygon([(1010,231),(1210,93),(1210,727),(1010,617)],fill=(155,135,70))
    # Limit perspective seams to their floor/ceiling planes.
    floor=Image.new('L',(W,H)); fd=ImageDraw.Draw(floor)
    fd.polygon([(0,H),(315,600),(958,600),(W,H)],fill=255)
    ceiling=Image.new('L',(W,H)); fd=ImageDraw.Draw(ceiling)
    fd.polygon([(0,0),(W,0),(970,226),(315,226)],fill=255)
    for mask,color,end_y in [(floor,(91,83,55),H),(ceiling,(119,111,73),0)]:
        lines=Image.new('RGB',(W,H)); ld=ImageDraw.Draw(lines)
        lines.paste(hall)
        for px in range(-300,1601,190):ld.line([vp,(px,end_y)],fill=color,width=2)
        for py in ([640,702,783] if end_y==H else [43,112,171,213]):
            ld.line([(0,py),(W,py)],fill=color,width=2)
        hall.paste(lines,(0,0),mask)
    d=ImageDraw.Draw(hall)
    for top,bottom,w in [(36,90,296),(131,159,155),(191,209,92),(231,242,56)]:
        cx=715
        d.polygon([(cx-w,top),(cx+w,top),(cx+w*.81,bottom),(cx-w*.81,bottom)],fill=(239,232,181))
        d.line([(cx-w,top),(cx+w,top)],fill=(252,249,219),width=3)
    arr=np.asarray(hall,dtype=np.float32)
    pattern=1.8*np.sin(x/4)+1.3*np.sin(y/8)+rng.normal(0,1.9,(H,W))
    vignette=np.clip(1-.25*((x-W*.55)/(W*.65))**2-.16*((y-H*.4)/H)**2,.6,1)
    hall=Image.fromarray(np.uint8(np.clip((arr+pattern[...,None])*vignette[...,None],0,255)))
    save(hall,'hall')

SR = 32000
def render_song(name, bpm, chords, melody, style, seed):
    # Eight measures, softly swung rhythm, original chord voicings and melody.
    rand=np.random.default_rng(seed); beat=60/bpm; duration=beat*32
    frames=round(duration*SR); mix=np.zeros((frames,2),dtype=np.float32)
    def add(sound, when, pan=0):
        at=int(when*SR)%frames; indices=(at+np.arange(len(sound)))%frames
        mix[indices,0]+=sound*math.sqrt((1-pan)/2)
        mix[indices,1]+=sound*math.sqrt((1+pan)/2)
    def tone(note, length, start, gain, kind, pan=0):
        t=np.arange(round(length*SR))/SR; f=440*2**((note-69)/12)
        phase=2*np.pi*f*t + .006*np.sin(2*np.pi*4.4*t)
        if kind=='keys':
            signal=np.sin(phase+.18*np.exp(-5*t)*np.sin(2*phase))+.22*np.sin(2*phase)*np.exp(-3*t)+.08*np.sin(3*phase)*np.exp(-6*t)
            env=(1-np.exp(-95*t))*np.exp(-1.4*t)
        elif kind=='bass':
            signal=np.sin(phase)+.22*np.sin(2*phase);env=(1-np.exp(-40*t))*np.exp(-2*t)
        else:
            signal=(np.sin(phase)+.30*np.sin(phase*1.002)+.22*np.sin(2*phase))/1.52;env=np.minimum(t/.25,1)*np.exp(-.35*t)
        env*=np.minimum((length-t)/.14,1).clip(0,1)
        add((gain*signal*env).astype(np.float32),start,pan)
    def drum(kind,start,gain):
        t=np.arange(round(SR*({'kick':.32,'snare':.17,'hat':.075}[kind])))/SR
        noise=rand.normal(0,1,len(t)); high=np.diff(noise,prepend=0)
        if kind=='kick': signal=np.sin(2*np.pi*(45*t+50*(1-np.exp(-50*t))/50))*np.exp(-13*t)
        elif kind=='snare': signal=(.50*noise+.26*np.sin(2*np.pi*175*t))*np.exp(-24*t)
        else: signal=high*.35*np.exp(-46*t)
        add(gain*signal,start,.18 if kind=='hat' else 0)
    for bar in range(8):
        root,voicing=chords[bar%len(chords)]; start=bar*4*beat
        for j,n in enumerate(voicing):
            tone(n,beat*3.85,start+j*.028,.087 if style!='ambient' else .065,'keys' if style!='ambient' else 'pad',-.48+.29*j)
            if style!='ambient': tone(n,beat*1.4,start+beat*2.56+j*.018,.031,'keys',.32-.22*j)
        tone(root,beat*1.85,start,.14,'bass')
        tone(root+12,beat*1.45,start+beat*2.48,.072,'bass')
        for b,n in melody[bar%len(melody)]:
            tone(n,beat*1.4,start+b*beat,.065,'keys' if style!='ambient' else 'pad',.36)
        if style!='ambient':
            for b in [0,2.48]: drum('kick',start+beat*b,.15)
            for b in [1,3]: drum('snare',start+beat*b,.095)
            for k in range(8): drum('hat',start+beat*(k/2+(.061 if k%2 else 0)),.031 if k%2 else .047)
    # Short stereo echo wraps naturally across the loop.
    mix += np.roll(mix[:,::-1].copy(),round(beat*.75*SR),axis=0)*.13
    mix=np.tanh(mix*1.45)*.82
    with wave.open(str(MUSIC/(name+'.wav')),'wb') as w:
        w.setnchannels(2);w.setsampwidth(2);w.setframerate(SR)
        w.writeframes(np.asarray(mix*32767,dtype='<i2').tobytes())

def songs():
    render_song('morning',82,[(48,[55,59,64,67]),(45,[55,60,64,69]),(41,[53,57,60,64]),(43,[55,59,62,65])],
        [[(.55,76),(2.05,79)],[(1.05,72),(2.55,76)],[(.55,77),(2.05,76)],[(1.55,74),(3,71)]],'beats',22)
    render_song('midnight',72,[(45,[55,59,60,64]),(41,[53,57,60,64]),(48,[55,59,62,64]),(43,[53,57,59,62])],
        [[(.5,72),(2.05,71)],[(1,69),(2.55,76)],[(.55,74),(2.05,72)],[(1.55,71),(3,67)]],'beats',31)
    render_song('afterhours',60,[(38,[50,57,60,64]),(41,[53,60,64,69]),(45,[57,60,64,71]),(43,[55,62,65,69])],
        [[(1,76)],[(2,72)],[(.5,71),(2.5,74)],[(2,67)]],'ambient',59)

def icon(path):
    im=Image.open(path).convert('RGBA')
    bounds=im.getchannel('A').point(lambda a:255 if a>=32 else 0).getbbox()
    if not bounds: raise ValueError('No visible toast pixels')
    im=im.crop(bounds); im.thumbnail((460,460),Image.Resampling.LANCZOS)
    canvas=Image.new('RGBA',(512,512))
    canvas.alpha_composite(im,((512-im.width)//2,(512-im.height)//2))
    canvas.save(ART/'toast-logo.png',optimize=True)

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--icon',type=Path)
    args=parser.parse_args()
    if args.icon: icon(args.icon)
    scenery()
    songs()
