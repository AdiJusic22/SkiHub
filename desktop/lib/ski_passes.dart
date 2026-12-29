part of 'main.dart';

class SkiPassesPage extends StatefulWidget {
  const SkiPassesPage({
    super.key,
    required this.api,
    required this.name,
    required this.onLogout,
  });
  final SkiHubApi api;
  final String name;
  final VoidCallback? onLogout;

  @override
  State<SkiPassesPage> createState() => _SkiPassesPageState();
}

class _SkiPassesPageState extends State<SkiPassesPage> {
  List<Map<String, dynamic>> _types = [];
  List<Map<String, dynamic>> _resorts = [];
  bool _loading = true;
  String? _error;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    if (!mounted) return;
    setState(() {
      _loading = true;
      _error = null;
    });
    try {
      final responses = await Future.wait([
        widget.api._request('GET', '/api/ski-passes/types'),
        widget.api._request('GET', '/api/ski-passes/resorts'),
      ]);
      if (!mounted) return;
      setState(() {
        _types = (responses[0]['items'] as List).cast<Map<String, dynamic>>();
        _resorts = (responses[1]['items'] as List).cast<Map<String, dynamic>>();
      });
    } on ApiException catch (e) {
      if (mounted) setState(() => _error = e.message);
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _editType([Map<String, dynamic>? type]) async {
    if (_resorts.isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text(
            'Prvo dodajte skijalište kroz Rentanje → Inventar opreme → Dodaj poslovnicu.',
          ),
        ),
      );
      return;
    }
    final values = await showDialog<Map<String, dynamic>>(
      context: context,
      builder: (_) => SkiPassTypeDialog(resorts: _resorts, type: type),
    );
    if (values == null || !mounted) return;
    try {
      final isNew = type == null;
      await widget.api._request(
        isNew ? 'POST' : 'PUT',
        isNew ? '/api/ski-passes/types' : '/api/ski-passes/types/${type['id']}',
        body: values,
      );
      await _load();
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text(
              isNew
                  ? 'Vrsta ski-karte je dodana.'
                  : 'Vrsta ski-karte je ažurirana.',
            ),
          ),
        );
      }
    } on ApiException catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context)
            .showSnackBar(SnackBar(content: Text(e.message)));
      }
    }
  }

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(
      title: const Text('Ski-karte'),
      actions: [
        const ThemeToggleButton(),
        Center(child: Text(widget.name)),
        const SizedBox(width: 16),
        IconButton(
          tooltip: 'Osvježi',
          onPressed: _loading ? null : _load,
          icon: const Icon(Icons.refresh),
        ),
        TextButton.icon(
          onPressed: widget.onLogout,
          icon: const Icon(Icons.logout),
          label: const Text('Odjavi se'),
        ),
        const SizedBox(width: 16),
      ],
    ),
    body: Padding(
      padding: const EdgeInsets.all(24),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Expanded(
                child: Text(
                  'Vrste ski-karata i cijene',
                  style: Theme.of(context).textTheme.headlineSmall,
                ),
              ),
              FilledButton.icon(
                onPressed: _loading ? null : () => _editType(),
                icon: const Icon(Icons.add),
                label: const Text('Dodaj vrstu karte'),
              ),
            ],
          ),
          const SizedBox(height: 16),
          const Card(
            child: ListTile(
              leading: Icon(Icons.info_outline),
              title: Text(
                'Kapacitet rezervacija: 250 karata po skijalištu dnevno',
              ),
              subtitle: Text(
                'Kapacitet će se provjeravati i zauzimati pri izradi rezervacije.',
              ),
            ),
          ),
          if (_error != null)
            Padding(
              padding: const EdgeInsets.only(top: 12),
              child: Text(
                _error!,
                style: TextStyle(color: Theme.of(context).colorScheme.error),
              ),
            ),
          Expanded(
            child: _loading
                ? const Center(child: CircularProgressIndicator())
                : _types.isEmpty
                ? const Center(
                    child: Text(
                      'Nema vrsta ski-karata. Dodajte prvu vrstu i cijenu.',
                    ),
                  )
                : ListView.separated(
                    itemCount: _types.length,
                    separatorBuilder: (_, _) => const Divider(height: 1),
                    itemBuilder: (context, index) {
                      final type = _types[index];
                      final audience = type['isChild'] == true
                          ? 'Dječija'
                          : 'Odrasla';
                      final days = type['durationDays'] as int;
                      return ListTile(
                        leading: const Icon(Icons.confirmation_number_outlined),
                        title: Text('${type['name']} · ${type['resort']}'),
                        subtitle: Text(
                          '$audience · $days ${days == 1 ? 'dan' : 'dana'} · ${type['price']} EUR · ${type['isActive'] == true ? 'Aktivna' : 'Neaktivna'}',
                        ),
                        trailing: IconButton(
                          tooltip: 'Uredi vrstu karte',
                          onPressed: () => _editType(type),
                          icon: const Icon(Icons.edit_outlined),
                        ),
                      );
                    },
                  ),
          ),
        ],
      ),
    ),
  );
}

class SkiPassTypeDialog extends StatefulWidget {
  const SkiPassTypeDialog({super.key, required this.resorts, this.type});
  final List<Map<String, dynamic>> resorts;
  final Map<String, dynamic>? type;

  @override
  State<SkiPassTypeDialog> createState() => _SkiPassTypeDialogState();
}

class _SkiPassTypeDialogState extends State<SkiPassTypeDialog> {
  final _form = GlobalKey<FormState>();
  final _name = TextEditingController();
  final _days = TextEditingController();
  final _price = TextEditingController();
  int? _resortId;
  bool _isChild = false;
  bool _isActive = true;

  @override
  void initState() {
    super.initState();
    final type = widget.type;
    _resortId = type?['resortId'] as int? ?? widget.resorts.first['id'] as int;
    _name.text = type?['name'] as String? ?? '';
    _days.text = '${type?['durationDays'] ?? 1}';
    _price.text = '${type?['price'] ?? ''}';
    _isChild = type?['isChild'] as bool? ?? false;
    _isActive = type?['isActive'] as bool? ?? true;
  }

  @override
  void dispose() {
    _name.dispose();
    _days.dispose();
    _price.dispose();
    super.dispose();
  }

  void _save() {
    if (!_form.currentState!.validate()) return;
    Navigator.pop(context, {
      'resortId': _resortId,
      'name': _name.text.trim(),
      'durationDays': int.parse(_days.text.trim()),
      'price': double.parse(_price.text.trim().replaceAll(',', '.')),
      'isChild': _isChild,
      'isActive': _isActive,
    });
  }

  @override
  Widget build(BuildContext context) => AlertDialog(
    title: Text(
      widget.type == null ? 'Nova vrsta ski-karte' : 'Uredi ski-kartu',
    ),
    content: SizedBox(
      width: 480,
      child: SingleChildScrollView(
        child: Form(
          key: _form,
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              DropdownButtonFormField<int>(
                initialValue: _resortId,
                decoration: const InputDecoration(labelText: 'Skijalište'),
                items: widget.resorts
                    .map(
                      (resort) => DropdownMenuItem<int>(
                        value: resort['id'] as int,
                        child: Text(resort['name'] as String),
                      ),
                    )
                    .toList(),
                onChanged: (value) => setState(() => _resortId = value),
                validator: (value) =>
                    value == null ? 'Odaberite skijalište.' : null,
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _name,
                maxLength: 120,
                decoration: const InputDecoration(
                  labelText: 'Naziv (npr. Dnevna, Poludnevna)',
                ),
                validator: (value) => value == null || value.trim().isEmpty
                    ? 'Unesite naziv karte.'
                    : null,
              ),
              TextFormField(
                controller: _days,
                decoration: const InputDecoration(
                  labelText: 'Trajanje u danima',
                ),
                keyboardType: TextInputType.number,
                validator: (value) {
                  final days = int.tryParse(value?.trim() ?? '');
                  return days == null || days < 1 || days > 14
                      ? 'Unesite trajanje od 1 do 14 dana.'
                      : null;
                },
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _price,
                decoration: const InputDecoration(labelText: 'Cijena (EUR)'),
                keyboardType: const TextInputType.numberWithOptions(
                  decimal: true,
                ),
                validator: (value) =>
                    value == null ||
                        !RegExp(r'^\d{1,16}([.,]\d{1,2})?$')
                            .hasMatch(value.trim())
                    ? 'Unesite cijenu s najviše dvije decimale.'
                    : null,
              ),
              SwitchListTile(
                contentPadding: EdgeInsets.zero,
                title: const Text('Dječija karta'),
                value: _isChild,
                onChanged: (value) => setState(() => _isChild = value),
              ),
              SwitchListTile(
                contentPadding: EdgeInsets.zero,
                title: const Text('Aktivna za rezervaciju'),
                value: _isActive,
                onChanged: (value) => setState(() => _isActive = value),
              ),
            ],
          ),
        ),
      ),
    ),
    actions: [
      TextButton(
        onPressed: () => Navigator.pop(context),
        child: const Text('Odustani'),
      ),
      FilledButton(onPressed: _save, child: const Text('Sačuvaj')),
    ],
  );
}
