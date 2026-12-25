# Relay server

A small program that lets friends join a game without anybody opening a port in their router. The host gets a code such as `K7QM4X`, the friends type it, and this server passes everything on between them.

**Only want to play?** Follow the [simple guide](GUIDE.md).

All of the code is in `Program.cs`. The server knows nothing about the game, saves nothing, and needs no settings.

## Ports

The computer that runs the server has to be reachable from the internet on these. The players need no open port.

| Port | For |
|---|---|
| TCP 9998 | Asking for codes |
| UDP 10000–10159 | The packets of the game, one port for each friend |

## Start it on this PC

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download). In this folder:

```
dotnet run
```

It says `The relay is running`. Ctrl+C stops it. If Windows asks about the firewall, allow it.

For friends from outside, open both lines of the table above in your router, to this PC. They then need your internet address.

**Try it by hand,** in PowerShell while it runs:

```powershell
$line = [Net.Sockets.TcpClient]::new("127.0.0.1", 9998)
$out = [IO.StreamWriter]::new($line.GetStream()); $out.AutoFlush = $true
$in = [IO.StreamReader]::new($line.GetStream())
$out.WriteLine("HOST"); $in.ReadLine()
```

The answer is a code and a key, for example `CODE K7QM4X 5F0C...`.

## Tell the game about it

Everybody in the party, also the host, types the address of the server into **Server for codes** on the Multiplayer page. The game remembers it. Then the host presses Host, and the lobby shows the code.

| Who | Types |
|---|---|
| The PC that runs the server itself | `127.0.0.1` |
| Others in the same home | The address of that PC at home, such as `192.168.1.9` |
| Friends from outside | Your internet address, or that of the rented server |

When there is a server for good, write its address into `DefaultServer` at the top of `scripts/RelayClient.cs`. Then nobody who gets a new build has to type it.

Joining by IP address works as before, also in the same party.

## Put it on a rented server

For a server with Debian or Ubuntu. The smallest one is enough. Write its address instead of `ADDRESS`.

**1. Build it for Linux,** on this PC in this folder:

```
dotnet publish -c Release -r linux-x64 --self-contained -p:PublishSingleFile=true -o publish
```

This makes one file, `publish/relay`, with everything in it. The server doesn't need .NET. For a Raspberry Pi with a 64-bit system, write `linux-arm64` instead of `linux-x64`.

**2. Copy it to the server:**

```
scp publish/relay root@ADDRESS:/opt/relay
```

**3. Let it start by itself.** Log in with `ssh root@ADDRESS`, and paste all of this:

```
chmod +x /opt/relay

cat > /etc/systemd/system/relay.service <<'END'
[Unit]
Description=Relay server of the game
After=network.target

[Service]
ExecStart=/opt/relay
Restart=always
DynamicUser=yes

[Install]
WantedBy=multi-user.target
END

systemctl daemon-reload
systemctl enable --now relay
```

**4. Open the ports,** still on the server. The first line keeps your own login working:

```
apt install -y ufw
ufw allow OpenSSH
ufw allow 9998/tcp
ufw allow 10000:10159/udp
ufw enable
```

Some providers also have a firewall on their website. Open the same ports there.

**5. Keep it safe:** log in with an SSH key instead of a password, and let updates install themselves with `apt install -y unattended-upgrades`.

## Look after it

| What | On the server |
|---|---|
| Is it running? | `systemctl status relay` |
| What happened? | `journalctl -u relay` |
| Restart it | `systemctl restart relay` |

**New version:** `systemctl stop relay`, then steps 1 and 2 again, then `systemctl start relay`. This throws out everybody who is playing with a code. The code stays the same, and they can join again with it. It can take up to a minute until their game notices.

**Can it be reached from outside?** In PowerShell on another network: `Test-NetConnection ADDRESS -Port 9998`. This only checks the codes, not the UDP ports.

## What the game has to say

Lines of text over TCP 9998, each with a line break at the end:

| Who | Says | Answer |
|---|---|---|
| Host | `HOST` | `CODE K7QM4X KEY` |
| Host whose line was broken | `HOST K7QM4X KEY` | The same code again, also after a restart of the server |
| Host, about every 20 seconds | `PING` | Nothing. Whoever is silent for a minute counts as gone |
| Friend | `JOIN K7QM4X` | `LANE 10000 SECRET`, and the server hangs up |
| | | The host also gets a `LANE`, with the same port and another secret |

`ERROR wrong` means that there is no such code, `ERROR full` that the party has 8 friends already, `ERROR busy` that no port is free, and `ERROR unknown` that the server didn't understand.

Then both send their secret as a UDP packet to the port of the lane, from the socket that the game plays with, and repeat it every few seconds. From then on, the server passes on everything else that they send to that port.

- The code works for as long as the host's line is open. Lanes stay open without it, so a fight goes on.
- A lane closes when one of the two is silent for a minute.

## Limits

They are at the top of `Program.cs`: 160 friends at once, 8 for each party, and 10 lines at the same time from one address. Strangers without a secret never get an answer from a lane.

Left out to keep it simple: a limit for how much somebody sends, and encryption. The game doesn't encrypt anything now either.
