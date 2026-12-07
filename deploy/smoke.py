"""Read-only checks for a staging portal reached through its public HTTPS edge."""

import json
import sys
from urllib.error import HTTPError
from urllib.request import Request, urlopen


def get(base, path):
    request = Request(base + path, headers={"Accept": "text/html, application/json"})
    try:
        with urlopen(request, timeout=15) as response:
            return response.status, response.headers, response.read()
    except HTTPError as error:
        return error.code, error.headers, error.read()


def main():
    if len(sys.argv) != 2 or not sys.argv[1].startswith("https://"):
        raise SystemExit("Usage: python smoke.py https://staging.example.ac.rw")

    base = sys.argv[1].rstrip("/")
    sign_in, sign_in_headers, html = get(base, "/portal/sign-in")
    assert sign_in == 200, f"Sign in returned {sign_in}"
    assert b"Sign in" in html, "Sign in page was not rendered"
    assert "content-security-policy" in sign_in_headers, "Sign in CSP is missing"
    assert "strict-transport-security" in sign_in_headers, "Sign in HSTS is missing"

    session, session_headers, body = get(base, "/api/v1/auth/session")
    assert session == 401, f"Anonymous session returned {session}"
    assert session_headers.get("Cache-Control") == "no-store", "Session response can be cached"
    assert json.loads(body).get("code") == "auth.required", "Unexpected anonymous session response"

    branding, _, body = get(base, "/api/v1/branding")
    assert branding == 200, f"Public branding returned {branding}"
    assert json.loads(body).get("shortName"), "Public branding is incomplete"

    print("Staging smoke checks passed: sign in, HTTPS headers, anonymous API boundary and public branding.")


if __name__ == "__main__":
    main()
