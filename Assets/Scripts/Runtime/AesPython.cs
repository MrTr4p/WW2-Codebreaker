namespace Codebreaker
{
    // Exported as scripts/aes_core.py: readable, dependency-free AES teaching code.
    public static class AesPython
    {
        public const string Library = @"""""""Educational AES-128 core and the game's authenticated CBC envelope.

The functions below expose AES rounds. Use a vetted crypto library for real apps.
AES1 = version : IV hex : CBC ciphertext hex : HMAC-SHA256 hex.
""""""
import hashlib
import hmac

S_BOX = bytes.fromhex('''
63 7c 77 7b f2 6b 6f c5 30 01 67 2b fe d7 ab 76
ca 82 c9 7d fa 59 47 f0 ad d4 a2 af 9c a4 72 c0
b7 fd 93 26 36 3f f7 cc 34 a5 e5 f1 71 d8 31 15
04 c7 23 c3 18 96 05 9a 07 12 80 e2 eb 27 b2 75
09 83 2c 1a 1b 6e 5a a0 52 3b d6 b3 29 e3 2f 84
53 d1 00 ed 20 fc b1 5b 6a cb be 39 4a 4c 58 cf
d0 ef aa fb 43 4d 33 85 45 f9 02 7f 50 3c 9f a8
51 a3 40 8f 92 9d 38 f5 bc b6 da 21 10 ff f3 d2
cd 0c 13 ec 5f 97 44 17 c4 a7 7e 3d 64 5d 19 73
60 81 4f dc 22 2a 90 88 46 ee b8 14 de 5e 0b db
e0 32 3a 0a 49 06 24 5c c2 d3 ac 62 91 95 e4 79
e7 c8 37 6d 8d d5 4e a9 6c 56 f4 ea 65 7a ae 08
ba 78 25 2e 1c a6 b4 c6 e8 dd 74 1f 4b bd 8b 8a
70 3e b5 66 48 03 f6 0e 61 35 57 b9 86 c1 1d 9e
e1 f8 98 11 69 d9 8e 94 9b 1e 87 e9 ce 55 28 df
8c a1 89 0d bf e6 42 68 41 99 2d 0f b0 54 bb 16
''')

def multiply_by_two(value):
    '''Double a byte using AES arithmetic, keeping the result in 0-255.'''
    shifted = value << 1
    if value & 0x80:
        shifted ^= 0x11B
    return shifted & 0xFF

def add_round_key(state, round_key):
    '''Combine each data byte with its matching round-key byte using XOR.'''
    return [value ^ key_byte for value, key_byte in zip(state, round_key)]

def sub_bytes(state):
    '''Replace every byte using the fixed AES substitution table.'''
    return [S_BOX[value] for value in state]

def shift_rows(state):
    '''Move row r left by r positions; the state is stored column by column.'''
    return [state[4 * ((column + row) % 4) + row]
            for column in range(4) for row in range(4)]

def mix_columns(state):
    '''Combine the four bytes in each column using AES arithmetic.'''
    result = []
    for offset in range(0, 16, 4):
        a, b, c, d = state[offset:offset + 4]
        a2, b2, c2, d2 = map(multiply_by_two, (a, b, c, d))
        result.extend([
            a2 ^ (b2 ^ b) ^ c ^ d,
            a ^ b2 ^ (c2 ^ c) ^ d,
            a ^ b ^ c2 ^ (d2 ^ d),
            (a2 ^ a) ^ b ^ c ^ d2,
        ])
    return result

def expand_key(key):
    '''Derive eleven 16-byte round keys from the original AES-128 key.'''
    if len(key) != 16:
        raise ValueError('AES-128 requires a 16-byte key.')
    expanded = list(key)
    round_constant = 1
    while len(expanded) < 176:
        word = expanded[-4:]
        if len(expanded) % 16 == 0:
            word = word[1:] + word[:1]
            word = [S_BOX[value] for value in word]
            word[0] ^= round_constant
            round_constant = multiply_by_two(round_constant)
        for value in word:
            expanded.append(expanded[-16] ^ value)
    return [expanded[offset:offset + 16] for offset in range(0, 176, 16)]

def encrypt_block(plaintext, key):
    '''Encrypt one 16-byte block: initial key addition, nine full rounds, final round.'''
    if len(plaintext) != 16:
        raise ValueError('AES encrypts one 16-byte block at a time.')
    round_keys = expand_key(key)
    # Before round one, add the first round key.
    state = add_round_key(list(plaintext), round_keys[0])
    for round_number in range(1, 10):
        state = sub_bytes(state)
        state = shift_rows(state)
        state = mix_columns(state)
        state = add_round_key(state, round_keys[round_number])
    # Round ten leaves out MixColumns.
    state = sub_bytes(state)
    state = shift_rows(state)
    state = add_round_key(state, round_keys[10])
    return bytes(state)


# Build the inverse substitution table for decryption.
INVERSE_S_BOX = [0] * 256
for index, value in enumerate(S_BOX):
    INVERSE_S_BOX[value] = index


def multiply(a, b):
    """"""Multiply two bytes using AES finite-field arithmetic.""""""
    result = 0
    for _ in range(8):
        if b & 1:
            result ^= a
        a = multiply_by_two(a)
        b >>= 1
    return result


def inverse_shift_rows(state):
    return [state[4 * ((column - row) % 4) + row]
            for column in range(4) for row in range(4)]


def inverse_mix_columns(state):
    result = []
    coefficients = ((14, 11, 13, 9), (9, 14, 11, 13),
                    (13, 9, 14, 11), (11, 13, 9, 14))
    for offset in range(0, 16, 4):
        column = state[offset:offset + 4]
        for row in coefficients:
            value = 0
            for coefficient, byte in zip(row, column):
                value ^= multiply(byte, coefficient)
            result.append(value)
    return result


def decrypt_block(ciphertext, key):
    """"""Undo the AES rounds for one 16-byte block.""""""
    if len(ciphertext) != 16:
        raise ValueError('AES requires a 16-byte block')
    round_keys = expand_key(key)
    state = add_round_key(list(ciphertext), round_keys[10])
    for round_number in range(9, 0, -1):
        state = inverse_shift_rows(state)
        state = [INVERSE_S_BOX[value] for value in state]
        state = add_round_key(state, round_keys[round_number])
        state = inverse_mix_columns(state)
    state = inverse_shift_rows(state)
    state = [INVERSE_S_BOX[value] for value in state]
    return bytes(add_round_key(state, round_keys[0]))


def decrypt_message(envelope, key_hex):
    """"""Verify the authentication tag, decrypt CBC, then remove PKCS#7 padding.""""""
    key = bytes.fromhex(key_hex)
    if len(key) != 16:
        raise ValueError('AES-128 requires 32 hex digits (16 key bytes)')
    fields = envelope.strip().split(':')
    if len(fields) != 4 or fields[0] != 'AES1':
        raise ValueError('Select a complete AES1 intercept')
    iv, ciphertext, tag = (bytes.fromhex(field) for field in fields[1:])
    if len(iv) != 16 or not ciphertext or len(ciphertext) % 16 or len(tag) != 32:
        raise ValueError('Invalid IV, ciphertext length or authentication tag')

    # Match the C# encrypt-then-MAC protocol. Authenticate BEFORE decryption.
    mac_key = hmac.new(key, b'CODEBREAKER-AES1-MAC', hashlib.sha256).digest()
    expected = hmac.new(mac_key, b'AES1' + iv + ciphertext, hashlib.sha256).digest()
    if not hmac.compare_digest(tag, expected):
        raise ValueError('Authentication failed: check your key and intercept')

    plaintext = bytearray()
    previous = iv
    for offset in range(0, len(ciphertext), 16):
        block = ciphertext[offset:offset + 16]
        decrypted = decrypt_block(block, key)
        plaintext.extend(a ^ b for a, b in zip(decrypted, previous))
        previous = block

    padding = plaintext[-1]
    if not 1 <= padding <= 16 or plaintext[-padding:] != bytes([padding]) * padding:
        raise ValueError('Invalid PKCS#7 padding')
    return plaintext[:-padding].decode('utf-8')
";
    }
}
