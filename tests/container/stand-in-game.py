import socket
import subprocess
import sys

port = int(sys.argv[1])
gears = subprocess.Popen(["glxgears", "-geometry", "1280x720"])

server = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
server.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
server.bind(("127.0.0.1", port))
server.listen()

while True:
    connection, _ = server.accept()

    with connection:
        commands = connection.recv(4096).decode()

        if "quit" in commands:
            break

        if "status" in commands:
            connection.sendall(b"hostname: stand-in\n")

        if "getpos" in commands:
            connection.sendall(b"setpos 100.000000 200.000000 300.000000;setang 0.000000 90.000000 0.000000\n")

gears.terminate()
