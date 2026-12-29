import 'dart:async';
import 'dart:convert';
import 'dart:io';
import 'dart:typed_data';

import 'package:file_selector/file_selector.dart';
import 'package:material_ui/material_ui.dart';
part 'catalog.dart';
part 'variants.dart';
part 'dashboard.dart';
part 'orders.dart';
part 'rentals.dart';
part 'ski_passes.dart';

const apiBaseUrl = String.fromEnvironment(
  'API_BASE_URL',
  defaultValue: 'http://localhost:5000',
);
final appThemeMode = ValueNotifier<ThemeMode>(ThemeMode.light);

void main() => runApp(const SkiHubApp());

class SkiHubApp extends StatelessWidget {
  const SkiHubApp({super.key});
  @override
  Widget build(BuildContext context) => ValueListenableBuilder<ThemeMode>(
    valueListenable: appThemeMode,
    builder: (context, mode, _) => MaterialApp(
      title: 'SkiHub administracija',
      debugShowCheckedModeBanner: false,
      themeMode: mode,
      theme: ThemeData(
        colorScheme: ColorScheme.fromSeed(seedColor: const Color(0xff146589)),
        useMaterial3: true,
        inputDecorationTheme: const InputDecorationTheme(
          border: OutlineInputBorder(),
        ),
      ),
      darkTheme: ThemeData(
        colorScheme: ColorScheme.fromSeed(
          seedColor: const Color(0xff146589),
          brightness: Brightness.dark,
        ),
        useMaterial3: true,
        inputDecorationTheme: const InputDecorationTheme(
          border: OutlineInputBorder(),
        ),
      ),
      home: const LoginPage(),
    ),
  );
}

class ThemeToggleButton extends StatelessWidget {
  const ThemeToggleButton({super.key});

  @override
  Widget build(BuildContext context) => ValueListenableBuilder<ThemeMode>(
    valueListenable: appThemeMode,
    builder: (context, mode, _) {
      final isDark = mode == ThemeMode.dark;
      return IconButton(
        tooltip: isDark ? 'Uključi svijetlu temu' : 'Uključi tamnu temu',
        onPressed: () =>
            appThemeMode.value = isDark ? ThemeMode.light : ThemeMode.dark,
        icon: Icon(
          isDark ? Icons.light_mode_outlined : Icons.dark_mode_outlined,
        ),
      );
    },
  );
}

class ApiException implements Exception {
  ApiException(this.message, [this.statusCode]);
  final String message;
  final int? statusCode;
}

class SkiHubApi {
  final HttpClient _client = HttpClient()
    ..connectionTimeout = const Duration(seconds: 8);
  String? _token;

  Future<Uint8List?> getPhoto(int productId) async {
    try {
      final request = await _client.getUrl(
        Uri.parse('$apiBaseUrl/api/catalog/products/$productId/photo'),
      );
      if (_token != null) {
        request.headers.set(HttpHeaders.authorizationHeader, 'Bearer $_token');
      }
      final response = await request.close().timeout(
        const Duration(seconds: 12),
      );
      if (response.statusCode == 404) {
        await response.drain<void>();
        return null;
      }
      if (response.statusCode != 200) {
        await response.drain<void>();
        throw ApiException('Slika nije dostupna.', response.statusCode);
      }
      final bytes = BytesBuilder(copy: false);
      await for (final chunk in response) {
        bytes.add(chunk);
      }
      return bytes.takeBytes();
    } on SocketException {
      throw ApiException('Nije moguće povezati se sa serverom.');
    } on TimeoutException {
      throw ApiException('Server ne odgovara.');
    }
  }

  Future<void> uploadPhoto(
    int productId,
    Uint8List bytes,
    String contentType,
  ) async {
    try {
      final request = await _client.putUrl(
        Uri.parse('$apiBaseUrl/api/catalog/products/$productId/photo'),
      );
      if (_token != null) {
        request.headers.set(HttpHeaders.authorizationHeader, 'Bearer $_token');
      }
      request.headers.contentType = ContentType.parse(contentType);
      request.contentLength = bytes.length;
      request.add(bytes);
      final response = await request.close().timeout(
        const Duration(seconds: 12),
      );
      final text = await response.transform(utf8.decoder).join();
      if (response.statusCode != 204) {
        final body = text.isEmpty
            ? <String, dynamic>{}
            : jsonDecode(text) as Map<String, dynamic>;
        throw ApiException(
          body['message'] as String? ?? 'Sliku nije moguće sačuvati.',
          response.statusCode,
        );
      }
    } on SocketException {
      throw ApiException('Nije moguće povezati se sa serverom.');
    } on TimeoutException {
      throw ApiException('Server ne odgovara.');
    } on FormatException {
      throw ApiException('Server je vratio neispravan odgovor.');
    } on HttpException {
      throw ApiException('Greška u komunikaciji sa serverom.');
    }
  }

  Future<Map<String, dynamic>> _request(
    String method,
    String path, {
    Map<String, dynamic>? body,
  }) async {
    try {
      final request = await _client.openUrl(
        method,
        Uri.parse('$apiBaseUrl$path'),
      );
      request.headers.contentType = ContentType.json;
      if (_token != null) {
        request.headers.set(HttpHeaders.authorizationHeader, 'Bearer $_token');
      }
      if (body != null) request.write(jsonEncode(body));
      final response = await request.close().timeout(
        const Duration(seconds: 12),
      );
      final text = await response.transform(utf8.decoder).join();
      final data = text.isEmpty
          ? <String, dynamic>{}
          : jsonDecode(text) as Map<String, dynamic>;
      if (response.statusCode < 200 || response.statusCode >= 300) {
        throw ApiException(
          data['message'] as String? ?? 'Zahtjev nije uspio. Pokušajte ponovo.',
          response.statusCode,
        );
      }
      return data;
    } on SocketException {
      throw ApiException(
        'Nije moguće povezati se sa serverom. Provjerite da li je pokrenut.',
      );
    } on TimeoutException {
      throw ApiException('Server ne odgovara. Pokušajte ponovo.');
    } on FormatException {
      throw ApiException('Server je vratio neispravan odgovor.');
    } on HttpException {
      throw ApiException('Greška u komunikaciji sa serverom.');
    }
  }

  Future<String> login(String email, String password) async {
    final login = await _request(
      'POST',
      '/api/auth/login',
      body: {'email': email, 'password': password},
    );
    _token = login['token'] as String;
    try {
      final profile = await _request('GET', '/api/profile/me');
      if (profile['role'] != 'Admin') {
        await logout();
        throw ApiException('Pristup je dozvoljen samo administratoru.');
      }
      return '${profile['firstName']} ${profile['lastName']}';
    } catch (_) {
      _token = null;
      rethrow;
    }
  }

  Future<void> logout() async {
    try {
      if (_token != null) await _request('POST', '/api/auth/logout');
    } finally {
      _token = null;
    }
  }

  void close() => _client.close(force: true);
}

class LoginPage extends StatefulWidget {
  const LoginPage({super.key});
  @override
  State<LoginPage> createState() => _LoginPageState();
}

class _LoginPageState extends State<LoginPage> {
  final _form = GlobalKey<FormState>();
  final _email = TextEditingController();
  final _password = TextEditingController();
  final _api = SkiHubApi();
  bool _busy = false;
  bool _obscure = true;
  String? _error;
  String? _name;

  @override
  void dispose() {
    _email.dispose();
    _password.dispose();
    _api.close();
    super.dispose();
  }

  Future<void> _login() async {
    if (!_form.currentState!.validate()) return;
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      final name = await _api.login(_email.text.trim(), _password.text);
      if (!mounted) return;
      _password.clear();
      setState(() => _name = name);
    } on ApiException catch (e) {
      if (mounted) setState(() => _error = e.message);
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _logout() async {
    setState(() => _busy = true);
    try {
      await _api.logout();
      if (mounted) {
        setState(() {
          _name = null;
          _error = null;
        });
      }
    } on ApiException catch (e) {
      if (mounted) {
        setState(() {
          _name = null;
          _error = 'Odjava na serveru nije potvrđena: ${e.message}';
        });
      }
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    if (_name != null) {
      return DashboardPage(
        api: _api,
        name: _name!,
        onLogout: _busy ? null : _logout,
      );
    }
    return Scaffold(
      backgroundColor: const Color(0xffeef4f7),
      body: Center(
        child: SingleChildScrollView(
          padding: const EdgeInsets.all(24),
          child: ConstrainedBox(
            constraints: const BoxConstraints(maxWidth: 420),
            child: Card(
              elevation: 2,
              child: Padding(
                padding: const EdgeInsets.all(32),
                child: Form(
                  key: _form,
                  child: Column(
                    mainAxisSize: MainAxisSize.min,
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      const Icon(
                        Icons.landscape,
                        size: 56,
                        color: Color(0xff146589),
                      ),
                      const SizedBox(height: 12),
                      Text(
                        'SkiHub',
                        textAlign: TextAlign.center,
                        style: Theme.of(context).textTheme.headlineMedium,
                      ),
                      const SizedBox(height: 4),
                      const Text(
                        'Prijava u administraciju',
                        textAlign: TextAlign.center,
                      ),
                      const SizedBox(height: 28),
                      TextFormField(
                        controller: _email,
                        enabled: !_busy,
                        keyboardType: TextInputType.emailAddress,
                        decoration: const InputDecoration(
                          labelText: 'E-mail adresa',
                        ),
                        validator: (value) =>
                            value == null ||
                                !RegExp(r'^[^\s@]+@[^\s@]+\.[^\s@]+$')
                                    .hasMatch(value.trim())
                            ? 'Unesite ispravnu e-mail adresu.'
                            : null,
                      ),
                      const SizedBox(height: 16),
                      TextFormField(
                        controller: _password,
                        enabled: !_busy,
                        obscureText: _obscure,
                        onFieldSubmitted: (_) => _busy ? null : _login(),
                        decoration: InputDecoration(
                          labelText: 'Lozinka',
                          suffixIcon: IconButton(
                            onPressed: () =>
                                setState(() => _obscure = !_obscure),
                            icon: Icon(
                              _obscure
                                  ? Icons.visibility
                                  : Icons.visibility_off,
                            ),
                            tooltip: _obscure
                                ? 'Prikaži lozinku'
                                : 'Sakrij lozinku',
                          ),
                        ),
                        validator: (value) => value == null || value.isEmpty
                            ? 'Unesite lozinku.'
                            : null,
                      ),
                      if (_error != null) ...[
                        const SizedBox(height: 16),
                        Text(
                          _error!,
                          style: TextStyle(
                            color: Theme.of(context).colorScheme.error,
                          ),
                        ),
                      ],
                      const SizedBox(height: 24),
                      FilledButton(
                        onPressed: _busy ? null : _login,
                        child: Padding(
                          padding: const EdgeInsets.all(12),
                          child: Text(
                            _busy ? 'Prijavljivanje...' : 'Prijavi se',
                          ),
                        ),
                      ),
                    ],
                  ),
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}
