const $ = selector => document.querySelector(selector);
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
    for (const node of section.querySelectorAll('h2,h3,p,li,dt,dd,pre,table,.note')) {
        if (node.matches('h2,h3,dt')) {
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
    if (!dialog.open && (event.key==='/' || ((event.ctrlKey || event.metaKey) && event.key==='k'))) {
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