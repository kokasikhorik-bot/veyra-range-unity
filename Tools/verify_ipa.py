#!/usr/bin/env python3
"""Validate a compiled iPhone payload; reject empty or source-only ZIP files."""
import plistlib
import sys
import zipfile
from pathlib import PurePosixPath

def verify(path):
    with zipfile.ZipFile(path) as archive:
        files = archive.namelist()
        infos = [p for p in files if len(PurePosixPath(p).parts) == 3
                 and p.startswith('Payload/') and p.endswith('.app/Info.plist')]
        if len(infos) != 1:
            raise ValueError('Expected exactly one Payload/*.app/Info.plist')
        info = plistlib.loads(archive.read(infos[0]))
        executable = info.get('CFBundleExecutable')
        if not executable or '/' in executable:
            raise ValueError('Invalid CFBundleExecutable')
        binary = str(PurePosixPath(infos[0]).parent / executable)
        magic = archive.read(binary)[:4]
        if magic not in (b'\xcf\xfa\xed\xfe', b'\xfe\xed\xfa\xcf', b'\xca\xfe\xba\xbe', b'\xbe\xba\xfe\xca', b'\xca\xfe\xba\xbf'):
            raise ValueError('App executable is not a Mach-O binary')
        if not info.get('CFBundleIdentifier'):
            raise ValueError('Missing bundle identifier')
        platforms = info.get('CFBundleSupportedPlatforms', [])
        if 'iPhoneOS' not in platforms:
            raise ValueError('Expected an iPhoneOS device app, not a simulator app')
        if any('/_CodeSignature/' in p for p in files):
            raise ValueError('This pipeline should produce an unsigned IPA')
        bad = archive.testzip()
        if bad:
            raise ValueError('Corrupt archive member: ' + bad)
        print('IPA verified:', info['CFBundleIdentifier'], 'device Mach-O executable and valid Payload layout')

if __name__ == '__main__':
    try:
        verify(sys.argv[1])
    except (ValueError, KeyError, zipfile.BadZipFile, IndexError) as error:
        print('IPA validation failed:', error, file=sys.stderr)
        sys.exit(1)
