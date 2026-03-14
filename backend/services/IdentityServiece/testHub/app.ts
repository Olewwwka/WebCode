import * as signalR from "@microsoft/signalr";

interface Friend {
    id: string;
    name: string;
    photoPath?: string;
    isOnline: boolean;
    lastOnline: string;
}

let friends: Friend[] = [];
let incoming: Friend[] = [];
let outgoing: Friend[] = [];
let jwtToken: string | null = null;
let connection: signalR.HubConnection | null = null;

function renderList(containerId: string, list: Friend[], actions?: (friend: Friend) => HTMLElement[]) {
    const container = document.getElementById(containerId);
    if (!container) return;
    container.innerHTML = "";
    list.forEach(f => {
        const div = document.createElement("div");
        div.textContent = `${f.name} - ${f.isOnline ? "Online" : "Offline"} (${new Date(f.lastOnline).toLocaleString()})`;
        if (actions) actions(f).forEach(btn => div.appendChild(btn));
        container.appendChild(div);
    });
}

async function loadFriends() {
    if (!jwtToken) return;
    try {
        const [fResp, inResp, outResp] = await Promise.all([
            fetch("http://localhost:5067/api/friends/friends", { headers: { "Authorization": `Bearer ${jwtToken}` } }),
            fetch("http://localhost:5067/api/friends/friends/incoming", { headers: { "Authorization": `Bearer ${jwtToken}` } }),
            fetch("http://localhost:5067/api/friends/friends/outgoing", { headers: { "Authorization": `Bearer ${jwtToken}` } }),
        ]);
        if (!fResp.ok || !inResp.ok || !outResp.ok) throw new Error("Failed to load friends");

        friends = await fResp.json();
        incoming = await inResp.json();
        outgoing = await outResp.json();
        render();
    } catch (err) { console.error(err); }
}

function render() {
    renderList("friends-list", friends, (f) => [
        createButton("Remove", async () => {
            await fetch(`http://localhost:5067/api/friends/friends/remove?friendId=${f.id}`, {
                method: "DELETE",
                headers: { "Authorization": `Bearer ${jwtToken}` }
            });
            await loadFriends();
        })
    ]);

    renderList("incoming-list", incoming, (f) => [
        createButton("Accept", async () => {
            await fetch(`http://localhost:5067/api/friends/friends/accept?friendId=${f.id}`, {
                method: "POST",
                headers: { "Authorization": `Bearer ${jwtToken}` }
            });
            await loadFriends();
        }),
        createButton("Decline", async () => {
            await fetch(`http://localhost:5067/api/friends/friends/decline?friendId=${f.id}`, {
                method: "POST",
                headers: { "Authorization": `Bearer ${jwtToken}` }
            });
            await loadFriends();
        })
    ]);

    renderList("outgoing-list", outgoing, (f) => [
        createButton("Cancel", async () => {
            await fetch(`http://localhost:5067/api/friends/friends/decline?friendId=${f.id}`, {
                method: "POST",
                headers: { "Authorization": `Bearer ${jwtToken}` }
            });
            await loadFriends();
        })
    ]);
}

function createButton(label: string, onClick: () => void) {
    const btn = document.createElement("button");
    btn.textContent = label;
    btn.onclick = onClick;
    return btn;
}

async function startConnection() {
    if (!jwtToken) return;
    connection = new signalR.HubConnectionBuilder()
        .withUrl("http://localhost:5067/hubs/presence", { accessTokenFactory: () => jwtToken || "" })
        .withAutomaticReconnect()
        .build();

    connection.on("UserOnline", (userId: string) => {
        const f = friends.find(x => x.id === userId);
        if (f) { f.isOnline = true; f.lastOnline = new Date().toISOString(); render(); }
    });

    connection.on("UserOffline", (userId: string) => {
        const f = friends.find(x => x.id === userId);
        if (f) { f.isOnline = false; f.lastOnline = new Date().toISOString(); render(); }
    });

    try { await connection.start(); console.log("SignalR connected"); }
    catch (err) { console.error(err); setTimeout(startConnection, 5000); }
}

document.getElementById("login-btn")!.addEventListener("click", async () => {
    const input = document.getElementById("jwt-input") as HTMLInputElement;
    jwtToken = input.value.trim();
    if (!jwtToken) return alert("Enter JWT");

    await loadFriends();
    await startConnection();
});

document.getElementById("add-friend-btn")!.addEventListener("click", async () => {
    if (!jwtToken) return alert("Login first");
    const input = document.getElementById("new-friend-id") as HTMLInputElement;
    const friendId = input.value.trim();
    if (!friendId) return alert("Enter Friend ID");

    try {
        await fetch(`http://localhost:5067/api/friends/friends/send?friendId=${friendId}`, {
            method: "POST",
            headers: { "Authorization": `Bearer ${jwtToken}` }
        });
        await loadFriends();
        input.value = "";
    } catch (err) { console.error(err); alert("Failed to send friend request"); }
});
