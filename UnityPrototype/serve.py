"""Local Santa Drift Web server. Open http://127.0.0.1:5197/ ."""
from http.server import ThreadingHTTPServer, SimpleHTTPRequestHandler
from pathlib import Path
import argparse
import functools
import mimetypes

parser = argparse.ArgumentParser()
parser.add_argument('--port', type=int, default=5197)
args = parser.parse_args()
mimetypes.add_type('application/wasm', '.wasm')
root = Path(__file__).resolve().parent / 'Builds' / 'Web'
handler = functools.partial(SimpleHTTPRequestHandler, directory=str(root))
server = ThreadingHTTPServer(('127.0.0.1', args.port), handler)
print(f'Santa Drift: http://127.0.0.1:{args.port}/', flush=True)
server.serve_forever()
