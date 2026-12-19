// 1200 x 675 design coordinates. The movement origin is always the initial contact.
function createTouchPad(cv, items, threshold) {
    const g=cv.getContext('2d'), pressed=new Map();
    const actions={attack:32, block:64, dash:128, use:256, pause:512, heal:1024};
    let stick=null, pulses=0, held=0, mode=0;
    const styles={
    "move": [
        "#43fff6",
        ""
    ],
    "attack": [
        "#44fff3",
        "M5 16L16 5L20 4L19 8L8 19Z M4 13L11 20L9 22L2 15Z M5 17L7 19L3 23L1 21Z"
    ],
    "block": [
        "#f4f8ff",
        "M12 2L21 6V12L19 17L16 20L12 23L8 20L5 17L3 12V6ZM12 5L5 8V12L7 16L12 20Z M12 5L19 8V12L17 16L12 20Z M12 7V18L16 15L17 11V9Z"
    ],
    "dash": [
        "#38c9ff",
        "M17 2H21V6H17ZM5 10L10 6L16 7L18 11L22 9L23 12L17 15L14 11L12 14L17 17V23H14V19L8 16L5 21H0V18H4L8 13L11 9L7 12ZM0 7H6V8H0ZM0 13H6V14H0Z"
    ],
    "use": [
        "#ffcd55",
        "M2 3L12 1V23L2 21ZM8 11V14H10V11ZM13 10H18V6L24 12L18 18V14H13Z"
    ],
    "pause": [
        "#51ffef",
        "M5 4H10V20H5ZM14 4H19V20H14Z"
    ],
    "heal": [
        "#59ffbc",
        "M8 2H16V5H8ZM9 6H15V9L20 13V21H4V13L9 9ZM11 12V15H8V17H11V20H13V17H16V15H13V12Z"
    ]
};
    function circle(r,fill,stroke,width){
        g.beginPath();g.arc(0,0,r,0,Math.PI*2);g.fillStyle=fill;g.fill();
        g.lineWidth=width;g.strokeStyle=stroke;g.stroke();
    }
    function draw(){
        g.clearRect(0,0,1200,675);
        if(mode!==1)return;
        for(const o of items){
            if(!o.on || (o.id==='move' && !stick))continue;
            const [c,path]=styles[o.id], d=o.d, r=d/2;
            const down=Array.from(pressed.values()).includes(o.id);
            g.save();g.translate(o.id==='move'?stick.x:o.x,o.id==='move'?stick.y:o.y);
            g.globalAlpha=down?1:o.alpha/100;g.shadowColor=c;g.shadowBlur=down?16:5;
            circle(r-2,down?c+'65':'#061329be',c,3);g.shadowBlur=0;
            circle(r-6,'transparent',c+'55',1);
            if(o.id==='move'){
                for(let j=0;j<4;j++){
                    g.rotate(Math.PI/2);g.fillStyle=(held & [2,4,1,8][j])?'#fff':c;
                    g.beginPath();g.moveTo(0,-r*.92);g.lineTo(-r*.102,-r*.76);g.lineTo(r*.102,-r*.76);g.fill();
                }
                g.translate(stick.dx,stick.dy);g.shadowBlur=9;circle(r*.28,c+'66',c,3);
            }else{
                g.scale(d/41,d/41);g.translate(-12,-12);g.shadowBlur=6;g.fillStyle=c;
                g.fill(new Path2D(path),'evenodd');
                if(o.id==='attack'){g.strokeStyle='#fff';g.lineWidth=1.5;g.beginPath();g.moveTo(8,16);g.lineTo(18,6);g.stroke()}
            }
            g.restore();
        }
    }
    function point(e){
        const b=cv.getBoundingClientRect();
        return [(e.clientX-b.left)*1200/b.width,(e.clientY-b.top)*675/b.height];
    }
    function down(e){
        if(!mode)return;
        cv.setPointerCapture(e.pointerId);
        if(mode===2){pulses|=256;return}
        const [x,y]=point(e);
        if(mode===3){
            // Match the recorder's rewind button in the game's 1280 x 720 UI.
            const u=x*1280/1200, v=y*720/675;
            pulses |= (u>=690 && u<=800 && v>=626 && v<=672) ? 2048 : 256;
            return;
        }
        const button=items.find(o=>o.on && o.id!=='move' && Math.hypot(x-o.x,y-o.y)<=o.d/2);
        const move=items.find(o=>o.id==='move');
        if(button){
            pressed.set(e.pointerId,button.id);
            pulses|=actions[button.id];
        }else if(x<114 && y>=98 && y<145){
            pulses|=1024; // existing potion counter
        }else if(move.on && x<600 && !stick){
            stick={id:e.pointerId,x,y,dx:0,dy:0,r:move.d/2};
        }
        draw();
    }
    function motion(e){
        if(!stick || stick.id!==e.pointerId)return;
        const [x,y]=point(e),dx=(x-stick.x)/stick.r,dy=(y-stick.y)/stick.r;
        const scale=stick.r*.64/Math.max(1,Math.hypot(dx,dy));
        stick.dx=dx*scale;stick.dy=dy*scale;
        // Hysteresis prevents repeated jumps near threshold. Reject shallow diagonals.
        const vertical=Math.abs(dy)>=threshold && Math.abs(dy)>=Math.abs(dx)*.82;
        const up=held&8 ? dy<-.30 : vertical && dy<0;
        const crouch=held&4 ? dy>.30 : vertical && dy>0;
        if(up && !(held&8))pulses|=16;
        held=(dx<-.25?1:dx>.25?2:0)|(up?8:crouch?4:0);
        draw();
    }
    function release(e){
        if(stick && stick.id===e.pointerId){stick=null;held=0}
        pressed.delete(e.pointerId);draw();
    }
    function reset(){pressed.clear();stick=null;held=pulses=0;draw()}
    cv.onpointerdown=down;cv.onpointermove=motion;
    cv.onpointerup=cv.onpointercancel=cv.onlostpointercapture=release;
    window.addEventListener('blur',reset);
    window.addEventListener('resize',reset);
    return {
        reset,
        dispose(){window.removeEventListener('blur',reset);window.removeEventListener('resize',reset)},
        poll(next){
            if(mode!==next){
                mode=next;cv.hidden=!mode;cv.style.display=mode?'block':'none';reset();
            }
            const result=held|pulses;pulses=0;return result;
        }
    };
}

if(navigator.maxTouchPoints && document.getElementById('game')){
    const pad=document.createElement('canvas');
    pad.width=1200;pad.height=675;pad.hidden=true;
    pad.style.cssText='position:fixed;inset:0;margin:auto;display:none;background:transparent;touch-action:none;user-select:none';
    document.getElementById('game').after(pad);
    const controls=createTouchPad(pad,[{"id":"move","x":134,"y":547,"d":214,"alpha":40,"on":true},{"id":"attack","x":1084,"y":569,"d":203,"alpha":85,"on":true},{"id":"block","x":891,"y":598,"d":121,"alpha":85,"on":true},{"id":"dash","x":942,"y":460,"d":118,"alpha":85,"on":true},{"id":"use","x":470,"y":518,"d":86,"alpha":85,"on":true},{"id":"pause","x":1148,"y":42,"d":56,"alpha":85,"on":true},{"id":"heal","x":795,"y":590,"d":78,"alpha":85,"on":false}],.65);
    window.utmTouch=mode=>controls.poll(mode);
}
