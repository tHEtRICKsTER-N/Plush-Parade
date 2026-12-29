const $ = selector => document.querySelector(selector);
$('#tool-demo').addEventListener('click',event=>{
    const button=event.target.closest('button');
    if (!button) return;
    const kind=button.dataset.kind;
    for (const item of event.currentTarget.querySelectorAll('[data-kind]')) {
        if (kind && item.dataset.kind!==kind) continue;
        item.disabled=Boolean(kind);
        item.textContent=item.textContent.split(' · ')[0]+(!kind?'':item===button?' · 0':' · 1 locked');
    }
    event.currentTarget.querySelector('p').textContent=kind?(kind==='info'?'Information used.':'Board change used.'):'Both allowances available.';
});
const sections = [...document.querySelectorAll('article section')];
const nav = $('#contents');
const entries = [];

function element(tag, text, parent) {
    const node = document.createElement(tag);
    node.textContent = text;
    parent.append(node);
    return node;
}

const links = sections.map((section, index) => {
    const title = section.querySelector('h2');
    const label = title.textContent;
    const number = String(index + 1).padStart(2, '0');
    if (section.dataset.group) element('h3', section.dataset.group, nav);
    const link = element('a', label, nav);
    link.href = '#' + section.id;
    link.dataset.n = title.dataset.n = number;
    let entry;
    for (const node of section.querySelectorAll('h2,h3,p,li,dt,dd,pre,table,.note,summary')) {
        if (node.matches('h2,h3,dt,summary')) {
            if (node.matches('summary')) node.id = node.parentElement.id + '-question';
            if (!node.id) node.id = section.id + '-' + node.textContent.toLowerCase().replace(/[^a-z0-9]+/g, '-');
            entry = { id:node.id, title:node.textContent, chapter:label, body:'' };
            entries.push(entry);
        } else entry.body += ' ' + node.textContent;
    }
    return link;
});

function highlight() {
    let index = sections.findLastIndex(s => s.getBoundingClientRect().top <= innerHeight*.28);
    if (innerHeight + scrollY >= document.documentElement.scrollHeight - 1) index = sections.length - 1;
    links.forEach((link,i) => {
        if (i === Math.max(0,index)) link.setAttribute('aria-current','location');
        else link.removeAttribute('aria-current');
    });
}
highlight();
addEventListener('scroll',highlight,{passive:true});
addEventListener('resize',highlight);
function menu(open) {
    nav.classList.toggle('open',open);
    $('#menu').setAttribute('aria-expanded',open);
    $('#menu').textContent = open ? 'Close' : 'Menu';
}
$('#menu').onclick = () => menu(!nav.classList.contains('open'));
$('#rail').addEventListener('click', e => {if (e.target.closest('a')) menu(false)});

const dialog = $('#search'), query = $('#query'), results = $('#results');
function search() {
    const terms = query.value.toLowerCase().trim().split(/\s+/);
    results.replaceChildren();
    const matches = entries.filter(e => {
        if (!terms[0]) return e.title === e.chapter;
        const text = (e.title + ' ' + e.chapter + e.body).toLowerCase();
        return terms.every(t => text.includes(t));
    }).sort((a,b)=>Number(b.title.toLowerCase().includes(terms[0]))-Number(a.title.toLowerCase().includes(terms[0])));
    for (const item of matches) {
        const link = element('a', item.title, results);
        link.href = '#' + item.id;
        element('small',item.chapter === item.title ? 'Open chapter' : item.chapter + ' · ' + item.body.trim().slice(0,100),link);
        link.onclick = () => dialog.close();
    }
    if (!matches.length) element('p','No matches. Try “seed”, “stitch” or a filename.',results);
    results.scrollTop = 0;
}
function openSearch() {
    menu(false);
    query.value = '';
    search();
    dialog.showModal();
    query.focus();
}
$('#find').onclick = openSearch;
$('#close').onclick = () => dialog.close();
query.oninput = search;
document.addEventListener('keydown',event => {
    if (!dialog.open && !event.target.matches('input,textarea') && (event.key==='/' || ((event.ctrlKey || event.metaKey) && event.key==='k'))) {
        event.preventDefault();
        openSearch();
    } else if (event.key==='Escape') menu(false);
    else if (event.target===query && event.key==='Enter') results.querySelector('a')?.click();
});

function release() {
    const space = Number($('#room').value), linked = $('#sewn').checked;
    const count = linked ? (space===8 ? 8 : 0) : Math.min(space,4);
    $('#num').value = space;
    $('#toyrow').replaceChildren();
    for (let i=0;i<8;i++) {
        const toy = element('span',i<4 ? 'C' : 'B',$('#toyrow'));
        if (i<count) toy.className = 'ready';
    }
    $('#answer').textContent = !space ? 'The belt is full. Wait for a collection.' :
        linked ? (count ? 'All eight leave together. The stitch breaks.' : 'Both groups need eight slots. Wait for ' + (8-space) + ' more.') :
        count + (count===1 ? ' chick leaves. ' : ' chicks leave. ') + (count===4 ? 'The bears move to the front.' : 'The remaining chicks stay in front.');
}
$('#room').oninput = $('#sewn').onchange = release;
release();
// Keep the control descriptions in one place, in the numbered key.
const map = $('.map');
const readout = $('.readout');
const choices = document.querySelectorAll('[data-mark]');
function selectMark(id, fromKey=false) {
    const item = $('#control-' + id);
    const pin = map.querySelector('[data-mark="' + id + '"]');
    choices.forEach(node => node.setAttribute('aria-pressed', String(node.dataset.mark === id)));
    map.querySelectorAll('[data-spot]').forEach(node =>
        node.classList.toggle('selected',node.dataset.spot === id));
    readout.replaceChildren();
    element('b', id + '. ' + item.querySelector('button').lastChild.textContent, readout);
    element('p', item.querySelector('p').textContent, readout);
    if (fromKey) {
        const scroller = $('.map-scroll');
        scroller.scrollLeft = pin.offsetLeft - scroller.clientWidth/2;
        $('.manual').scrollIntoView({block:'center'});
        pin.focus({preventScroll:true});
    }
}
for (const node of choices) node.onclick = () => selectMark(node.dataset.mark,!!node.closest('.key'));
selectMark('1');

const filter = $('#script-filter');
function filterScripts() {
    const terms = filter.value.toLowerCase().trim().split(/\s+/);
    let count=0;
    for (const list of document.querySelectorAll('#scripts dl')) {
        let visible = false;
        for (const term of list.querySelectorAll('dt')) {
            const desc = term.nextElementSibling;
            const haystack = (term.textContent + ' ' + desc.textContent).toLowerCase();
            const show = terms.every(word=>haystack.includes(word));
            term.hidden = desc.hidden = !show;
            if (show) {count++; visible=true;}
        }
        const path = list.previousElementSibling;
        list.hidden = path.hidden = path.previousElementSibling.hidden = !visible;
    }
    $('#match-count').textContent = count ? count + (count===1?' entry':' entries') : 'No matching entries. Try a shorter term.';
}
filter.oninput = filterScripts;
filterScripts();

function revealTarget(hash) {
    const target = document.getElementById(hash.slice(1));
    if (!target) return;
    if (target.closest('#scripts') && filter.value) {
        filter.value='';
        filterScripts();
    }
    const details = target.closest('details');
    if (details) details.open = true;
    if (target.matches('details,summary,#scripts dt')) target.scrollIntoView({block:'start'});
}
addEventListener('hashchange',()=>revealTarget(location.hash));
document.addEventListener('click',event=>{
    const link=event.target.closest('a[href^="#"]');
    if (link) revealTarget(link.hash);
});
revealTarget(location.hash);
