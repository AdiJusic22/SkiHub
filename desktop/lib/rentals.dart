part of 'main.dart';

class RentalsPage extends StatefulWidget {
  const RentalsPage({
    super.key,
    required this.api,
    required this.name,
    required this.onLogout,
  });
  final SkiHubApi api;
  final String name;
  final VoidCallback? onLogout;
  @override
  State<RentalsPage> createState() => _RentalsPageState();
}

class _RentalsPageState extends State<RentalsPage> {
  List<Map<String, dynamic>> _reservations = [];
  int _page = 1, _total = 0;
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
      final data = await widget.api._request(
        'GET',
        '/api/rentals/reservations?page=$_page&pageSize=20',
      );
      if (mounted)
        setState(() {
          _reservations = (data['items'] as List).cast<Map<String, dynamic>>();
          _total = data['totalCount'] as int;
        });
    } on ApiException catch (e) {
      if (mounted) setState(() => _error = e.message);
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _createReservation() async {
    try {
      final responses = await Future.wait([
        widget.api._request('GET', '/api/rentals/shops'),
        widget.api._request('GET', '/api/rentals/variants?page=1&pageSize=100'),
      ]);
      final shops = (responses[0]['items'] as List)
          .cast<Map<String, dynamic>>();
      final variants = (responses[1]['items'] as List)
          .cast<Map<String, dynamic>>();
      if (!mounted) return;
      if (shops.isEmpty || variants.isEmpty) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text(
              'Za rezervaciju prvo unesite poslovnicu i opremu s cijenom najma.',
            ),
          ),
        );
        return;
      }
      final request = await showDialog<Map<String, dynamic>>(
        context: context,
        builder: (_) =>
            RentalReservationDialog(shops: shops, variants: variants),
      );
      if (request == null || !mounted) return;
      await widget.api._request(
        'POST',
        '/api/rentals/reservations/admin',
        body: request,
      );
      _page = 1;
      await _load();
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(content: Text('Rezervacija je napravljena.')),
        );
      }
    } on ApiException catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context)
            .showSnackBar(SnackBar(content: Text(e.message)));
      }
    }
  }

  String _statusName(int value) => switch (value) {
    1 => 'Rezervisano',
    2 => 'Izdato',
    3 => 'Vraćeno',
    4 => 'Otkazano',
    _ => 'Nepoznat status',
  };

  String _returnConditionName(int? value) => switch (value) {
    1 => 'ispravno',
    2 => 'za servis',
    3 => 'osteceno',
    _ => 'nije evidentirano',
  };

  String _reservationDetails(Map<String, dynamic> r, int status) {
    final lines = <String>[
      '${r['customer']} | ${r['shop']} | ${r['startDate']} - ${r['endDate']}',
      '${_statusName(status)} | ${r['dailyRate']} EUR/dan',
    ];
    if (r['issuedAtUtc'] != null)
      lines.add(
        'Izdato: ${r['issuedAtUtc']} | ${r['issuedBy'] ?? 'zaposlenik'}',
      );
    final codes = (r['inventoryCodes'] as List? ?? []).cast<String>();
    if (codes.isNotEmpty) {
      lines.add('Inventarski kodovi: ${codes.join(', ')}');
    } else if (status == 2) {
      lines.add('Inventarski kodovi nisu vezani za ovu rezervaciju.');
    }
    if (r['returnedAtUtc'] != null) {
      lines.add(
        'Povrat: ${r['returnedAtUtc']} | ${r['returnedBy'] ?? 'zaposlenik'}',
      );
      lines.add(
        'Stanje: ${_returnConditionName(r['returnCondition'] as int?)} | naknada ${r['lateFee']} EUR',
      );
      final notes = r['returnNotes'] as String?;
      if (notes != null && notes.isNotEmpty) lines.add('Napomena: $notes');
    }
    return lines.join('\n');
  }

  Future<void> _status(Map<String, dynamic> reservation, int value) async {
    Map<String, dynamic> body = {'status': value};
    if (value == 3) {
      final result = await showDialog<Map<String, dynamic>>(
        context: context,
        builder: (_) => RentalReturnDialog(reservation: reservation),
      );
      if (result == null) return;
      body = {...body, ...result};
    }
    try {
      await widget.api._request(
        'PUT',
        '/api/rentals/reservations/${reservation['id']}/status',
        body: body,
      );
      await _load();
    } on ApiException catch (e) {
      if (mounted)
        ScaffoldMessenger.of(context)
            .showSnackBar(SnackBar(content: Text(e.message)));
    }
  }

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(
      title: const Text('Rentanje'),
      actions: [
        const ThemeToggleButton(),
        FilledButton.tonalIcon(
          onPressed: _loading ? null : _createReservation,
          icon: const Icon(Icons.add_task),
          label: const Text('Nova rezervacija'),
        ),
        FilledButton.tonalIcon(
          onPressed: () => Navigator.push(
            context,
            MaterialPageRoute<void>(
              builder: (_) => RentalInventoryPage(
                api: widget.api,
                name: widget.name,
                onLogout: widget.onLogout,
              ),
            ),
          ),
          icon: const Icon(Icons.inventory_2_outlined),
          label: const Text('Inventar opreme'),
        ),
        const SizedBox(width: 16),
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
    body: _loading
        ? const Center(child: CircularProgressIndicator())
        : _error != null
        ? Center(child: Text(_error!))
        : Column(
            children: [
              Expanded(
                child: _reservations.isEmpty
                    ? const Center(child: Text('Nema rezervacija za najam.'))
                    : ListView.separated(
                        padding: const EdgeInsets.all(24),
                        itemCount: _reservations.length,
                        separatorBuilder: (_, _) => const SizedBox(height: 12),
                        itemBuilder: (context, index) {
                          final r = _reservations[index];
                          final status = r['status'] as int;
                          return Card(
                            child: ListTile(
                              leading: const Icon(Icons.downhill_skiing),
                              title: Text(
                                '${r['product']} · ${r['size']} · ${r['quantity']} kom.',
                              ),
                              subtitle: Text(_reservationDetails(r, status)),
                              isThreeLine: true,
                              trailing: Wrap(
                                spacing: 8,
                                children: [
                                  if (status == 1)
                                    OutlinedButton(
                                      onPressed: () => _status(r, 2),
                                      child: const Text('Izdaj'),
                                    ),
                                  if (status == 1)
                                    OutlinedButton(
                                      onPressed: () => _status(r, 4),
                                      child: const Text('Otkaži'),
                                    ),
                                  if (status == 2)
                                    FilledButton.tonal(
                                      onPressed: () => _status(r, 3),
                                      child: const Text('Evidentiraj povrat'),
                                    ),
                                ],
                              ),
                            ),
                          );
                        },
                      ),
              ),
              Padding(
                padding: const EdgeInsets.fromLTRB(16, 4, 16, 12),
                child: Row(
                  mainAxisAlignment: MainAxisAlignment.end,
                  children: [
                    Text('Ukupno: $_total'),
                    IconButton(
                      tooltip: 'Prethodna stranica',
                      onPressed: _page > 1
                          ? () {
                              setState(() => _page--);
                              _load();
                            }
                          : null,
                      icon: const Icon(Icons.chevron_left),
                    ),
                    Text('$_page'),
                    IconButton(
                      tooltip: 'Sljedeća stranica',
                      onPressed: _page * 20 < _total
                          ? () {
                              setState(() => _page++);
                              _load();
                            }
                          : null,
                      icon: const Icon(Icons.chevron_right),
                    ),
                  ],
                ),
              ),
            ],
          ),
  );
}

class RentalInventoryPage extends StatefulWidget {
  const RentalInventoryPage({
    super.key,
    required this.api,
    required this.name,
    required this.onLogout,
  });
  final SkiHubApi api;
  final String name;
  final VoidCallback? onLogout;
  @override
  State<RentalInventoryPage> createState() => _RentalInventoryPageState();
}

class _RentalInventoryPageState extends State<RentalInventoryPage> {
  List<Map<String, dynamic>> _shops = [], _units = [];
  final _searchController = TextEditingController();
  int? _shopId;
  int _page = 1, _total = 0;
  bool _loading = true;
  String? _error;

  @override
  void initState() {
    super.initState();
    _load();
  }

  @override
  void dispose() {
    _searchController.dispose();
    super.dispose();
  }

  Future<void> _load() async {
    if (!mounted) return;
    setState(() {
      _loading = true;
      _error = null;
    });
    try {
      final responses = await Future.wait([
        widget.api._request('GET', '/api/rentals/shops'),
        widget.api._request(
          'GET',
          Uri(
            path: '/api/rentals/inventory',
            queryParameters: {
              'page': '$_page',
              'pageSize': '20',
              if (_shopId != null) 'shopId': '$_shopId',
              if (_searchController.text.trim().isNotEmpty)
                'search': _searchController.text.trim(),
            },
          ).toString(),
        ),
      ]);
      if (!mounted) return;
      setState(() {
        _shops = (responses[0]['items'] as List).cast<Map<String, dynamic>>();
        _units = (responses[1]['items'] as List).cast<Map<String, dynamic>>();
        _total = responses[1]['totalCount'] as int;
      });
    } on ApiException catch (e) {
      if (mounted) setState(() => _error = e.message);
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  String _dateQuery(DateTime date) => date.toIso8601String().substring(0, 10);

  Future<void> _checkAvailability() async {
    final today = DateUtils.dateOnly(DateTime.now());
    final startDate = await showDatePicker(
      context: context,
      initialDate: today,
      firstDate: today,
      lastDate: today.add(const Duration(days: 365)),
      helpText: 'Odaberite pocetni datum najma',
    );
    if (startDate == null || !mounted) return;
    final endDate = await showDatePicker(
      context: context,
      initialDate: startDate,
      firstDate: startDate,
      lastDate: startDate.add(const Duration(days: 30)),
      helpText: 'Odaberite zavrsni datum najma',
    );
    if (endDate == null || !mounted) return;

    try {
      final data = await widget.api._request(
        'GET',
        Uri(
          path: '/api/rentals/availability',
          queryParameters: {
            'startDate': _dateQuery(startDate),
            'endDate': _dateQuery(endDate),
            if (_shopId != null) 'shopId': '$_shopId',
          },
        ).toString(),
      );
      if (!mounted) return;
      final items = (data['items'] as List).cast<Map<String, dynamic>>();
      await showDialog<void>(
        context: context,
        builder: (_) => AlertDialog(
          title: Text(
            'Raspolozivost ${_dateQuery(startDate)} - ${_dateQuery(endDate)}',
          ),
          content: SizedBox(
            width: 620,
            height: 420,
            child: items.isEmpty
                ? const Center(
                    child: Text(
                      'Nema raspolozive opreme za ovaj period i poslovnicu.',
                    ),
                  )
                : ListView.separated(
                    itemCount: items.length,
                    separatorBuilder: (_, _) => const Divider(height: 1),
                    itemBuilder: (_, index) {
                      final item = items[index];
                      return ListTile(
                        title: Text('${item['product']} - ${item['size']}'),
                        subtitle: Text(
                          '${item['sku']} | ${item['shop']} | ${item['dailyRate']} EUR/dan',
                        ),
                        trailing: Text('${item['availableUnits']} kom.'),
                      );
                    },
                  ),
          ),
          actions: [
            FilledButton(
              onPressed: () => Navigator.pop(context),
              child: const Text('Zatvori'),
            ),
          ],
        ),
      );
    } on ApiException catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context)
            .showSnackBar(SnackBar(content: Text(e.message)));
      }
    }
  }

  String _equipmentStatus(int status) => switch (status) {
    1 => 'Dostupno',
    2 => 'Servis',
    3 => 'Oštećeno',
    4 => 'Izdato',
    _ => 'Nepoznato',
  };

  Future<void> _addShop() async {
    final values = await showDialog<List<String>>(
      context: context,
      builder: (_) => const RentalShopDialog(),
    );
    if (values == null || !mounted) return;
    try {
      await widget.api._request(
        'POST',
        '/api/rentals/shops',
        body: {'resortName': values[0], 'shopName': values[1]},
      );
      await _load();
    } on ApiException catch (e) {
      if (mounted)
        ScaffoldMessenger.of(context)
            .showSnackBar(SnackBar(content: Text(e.message)));
    }
  }

  Future<void> _addUnit() async {
    if (_shops.isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Prvo dodajte skijalište i poslovnicu.')),
      );
      return;
    }
    try {
      final data = await widget.api._request(
        'GET',
        '/api/rentals/variants?page=1&pageSize=100',
      );
      final variants = (data['items'] as List).cast<Map<String, dynamic>>();
      if (variants.isEmpty) {
        if (mounted)
          ScaffoldMessenger.of(context).showSnackBar(
            const SnackBar(
              content: Text(
                'Prvo postavite cijenu najma na varijanti proizvoda.',
              ),
            ),
          );
        return;
      }
      if (!mounted) return;
      final values = await showDialog<List<String>>(
        context: context,
        builder: (_) => RentalUnitDialog(
          shops: _shops,
          variants: variants,
          initialShopId: _shopId,
        ),
      );
      if (values == null || !mounted) return;
      await widget.api._request(
        'POST',
        '/api/rentals/inventory',
        body: {
          'variantId': int.parse(values[0]),
          'shopId': int.parse(values[1]),
          'inventoryCode': values[2],
        },
      );
      _shopId = int.parse(values[1]);
      _searchController.clear();
      _page = 1;
      await _load();
    } on ApiException catch (e) {
      if (mounted)
        ScaffoldMessenger.of(context)
            .showSnackBar(SnackBar(content: Text(e.message)));
    }
  }

  Future<void> _setStatus(Map<String, dynamic> unit, int status) async {
    final note = await showDialog<String>(
      context: context,
      builder: (_) => EquipmentStatusDialog(
        status: status,
        requiresNote: status != 1 || unit['status'] != 1,
      ),
    );
    if (note == null) return;
    try {
      await widget.api._request(
        'PUT',
        '/api/rentals/inventory/${unit['id']}/status',
        body: {'status': status, 'note': note},
      );
      await _load();
    } on ApiException catch (e) {
      if (mounted)
        ScaffoldMessenger.of(context)
            .showSnackBar(SnackBar(content: Text(e.message)));
    }
  }

  Future<void> _showHistory(Map<String, dynamic> unit) async {
    try {
      final result = await widget.api._request(
        'GET',
        '/api/rentals/inventory/${unit['id']}/history?page=1&pageSize=20',
      );
      if (!mounted) return;
      final entries = (result['items'] as List).cast<Map<String, dynamic>>();
      await showDialog<void>(
        context: context,
        builder: (_) => AlertDialog(
          title: Text('Historija: ${unit['inventoryCode']}'),
          content: SizedBox(
            width: 520,
            height: 360,
            child: entries.isEmpty
                ? const Center(child: Text('Nema promjena stanja.'))
                : ListView.separated(
                    itemCount: entries.length,
                    separatorBuilder: (_, _) => const Divider(),
                    itemBuilder: (_, i) {
                      final entry = entries[i];
                      return ListTile(
                        dense: true,
                        title: Text(
                          '${_equipmentStatus(entry['previousStatus'] as int)} -> ${_equipmentStatus(entry['status'] as int)}',
                        ),
                        subtitle: Text(
                          '${entry['changedAtUtc']} | ${entry['changedBy']}\n${entry['note']}',
                        ),
                      );
                    },
                  ),
          ),
          actions: [
            FilledButton(
              onPressed: () => Navigator.pop(context),
              child: const Text('Zatvori'),
            ),
          ],
        ),
      );
    } on ApiException catch (e) {
      if (mounted)
        ScaffoldMessenger.of(context)
            .showSnackBar(SnackBar(content: Text(e.message)));
    }
  }

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(
      title: const Text('Inventar opreme za najam'),
      actions: [
        const ThemeToggleButton(),
        Center(child: Text(widget.name)),
        const SizedBox(width: 16),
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
                  'Fizički komadi i poslovnice',
                  style: Theme.of(context).textTheme.headlineSmall,
                ),
              ),
              OutlinedButton.icon(
                onPressed: _loading ? null : _checkAvailability,
                icon: const Icon(Icons.event_available_outlined),
                label: const Text('Provjeri raspolozivost'),
              ),
              const SizedBox(width: 12),
              OutlinedButton.icon(
                onPressed: _loading ? null : _addShop,
                icon: const Icon(Icons.store_mall_directory_outlined),
                label: const Text('Dodaj poslovnicu'),
              ),
              const SizedBox(width: 12),
              FilledButton.icon(
                onPressed: _loading ? null : _addUnit,
                icon: const Icon(Icons.add),
                label: const Text('Dodaj komad opreme'),
              ),
            ],
          ),
          const SizedBox(height: 16),
          Row(
            children: [
              SizedBox(
                width: 360,
                child: DropdownButtonFormField<int?>(
                  initialValue: _shopId,
                  decoration: const InputDecoration(
                    labelText: 'Poslovnica',
                    isDense: true,
                  ),
                  items: [
                    const DropdownMenuItem<int?>(
                      value: null,
                      child: Text('Sve poslovnice'),
                    ),
                    ..._shops.map(
                      (shop) => DropdownMenuItem<int?>(
                        value: shop['id'] as int,
                        child: Text('${shop['resort']} · ${shop['name']}'),
                      ),
                    ),
                  ],
                  onChanged: _loading
                      ? null
                      : (value) {
                          setState(() {
                            _shopId = value;
                            _page = 1;
                          });
                          _load();
                        },
                ),
              ),
              const SizedBox(width: 16),
              Text('Poslovnica: ${_shops.length}'),
            ],
          ),
          const SizedBox(height: 12),
          SizedBox(
            width: 520,
            child: TextField(
              controller: _searchController,
              decoration: InputDecoration(
                labelText: 'Traži po inventarskom kodu, SKU-u ili proizvodu',
                prefixIcon: const Icon(Icons.search),
                suffixIcon: IconButton(
                  tooltip: 'Očisti pretragu',
                  onPressed: _searchController.text.isEmpty
                      ? null
                      : () {
                          _searchController.clear();
                          setState(() => _page = 1);
                          _load();
                        },
                  icon: const Icon(Icons.clear),
                ),
              ),
              textInputAction: TextInputAction.search,
              onChanged: (_) => setState(() {}),
              onSubmitted: (_) {
                setState(() => _page = 1);
                _load();
              },
            ),
          ),
          const SizedBox(height: 16),
          if (_error != null)
            Text(
              _error!,
              style: TextStyle(color: Theme.of(context).colorScheme.error),
            ),
          Expanded(
            child: _loading
                ? const Center(child: CircularProgressIndicator())
                : _units.isEmpty
                ? const Center(
                    child: Text(
                      'Nema evidentirane opreme. Dodajte poslovnicu i komade za najam.',
                    ),
                  )
                : ListView.separated(
                    itemCount: _units.length,
                    separatorBuilder: (_, _) => const Divider(height: 1),
                    itemBuilder: (context, index) {
                      final unit = _units[index];
                      final status = unit['status'] as int;
                      return ListTile(
                        leading: const Icon(Icons.downhill_skiing),
                        title: Text(
                          '${unit['inventoryCode']} · ${unit['product']} · ${unit['size']}',
                        ),
                        subtitle: Text(
                          '${unit['sku']} | ${unit['shop']} | ${unit['dailyRate']} EUR/dan | ${_equipmentStatus(status)}'
                          '${(unit['statusNote'] as String? ?? '').isEmpty ? '' : '\nNapomena: ${unit['statusNote']}'}',
                        ),
                        trailing: Wrap(
                          children: [
                            IconButton(
                              tooltip: 'Historija stanja',
                              onPressed: () => _showHistory(unit),
                              icon: const Icon(Icons.history),
                            ),
                            if (status != 4)
                              PopupMenuButton<int>(
                                tooltip: 'Promijeni stanje',
                                onSelected: (value) => _setStatus(unit, value),
                                itemBuilder: (_) => const [
                                  PopupMenuItem(
                                    value: 1,
                                    child: Text('Dostupno / servis zavr?en'),
                                  ),
                                  PopupMenuItem(
                                    value: 2,
                                    child: Text('Blokiraj za servis'),
                                  ),
                                  PopupMenuItem(
                                    value: 3,
                                    child: Text('Ozna?i kao o?te?eno'),
                                  ),
                                ],
                              ),
                          ],
                        ),
                      );
                    },
                  ),
          ),
          Row(
            mainAxisAlignment: MainAxisAlignment.end,
            children: [
              Text('Ukupno: $_total'),
              IconButton(
                tooltip: 'Prethodna stranica',
                onPressed: !_loading && _page > 1
                    ? () {
                        setState(() => _page--);
                        _load();
                      }
                    : null,
                icon: const Icon(Icons.chevron_left),
              ),
              Text('$_page'),
              IconButton(
                tooltip: 'Sljedeća stranica',
                onPressed: !_loading && _page * 20 < _total
                    ? () {
                        setState(() => _page++);
                        _load();
                      }
                    : null,
                icon: const Icon(Icons.chevron_right),
              ),
            ],
          ),
        ],
      ),
    ),
  );
}

class RentalShopDialog extends StatefulWidget {
  const RentalShopDialog({super.key});
  @override
  State<RentalShopDialog> createState() => _RentalShopDialogState();
}

class _RentalShopDialogState extends State<RentalShopDialog> {
  final _form = GlobalKey<FormState>();
  final _resort = TextEditingController(), _shop = TextEditingController();
  @override
  void dispose() {
    _resort.dispose();
    _shop.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => AlertDialog(
    title: const Text('Nova poslovnica'),
    content: SizedBox(
      width: 420,
      child: Form(
        key: _form,
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            TextFormField(
              controller: _resort,
              maxLength: 160,
              decoration: const InputDecoration(labelText: 'Skijalište'),
              validator: (v) => v == null || v.trim().isEmpty
                  ? 'Unesite naziv skijališta.'
                  : null,
            ),
            TextFormField(
              controller: _shop,
              maxLength: 160,
              decoration: const InputDecoration(labelText: 'Naziv poslovnice'),
              validator: (v) => v == null || v.trim().isEmpty
                  ? 'Unesite naziv poslovnice.'
                  : null,
            ),
          ],
        ),
      ),
    ),
    actions: [
      TextButton(
        onPressed: () => Navigator.pop(context),
        child: const Text('Odustani'),
      ),
      FilledButton(
        onPressed: () {
          if (_form.currentState!.validate())
            Navigator.pop(context, [_resort.text.trim(), _shop.text.trim()]);
        },
        child: const Text('Sačuvaj'),
      ),
    ],
  );
}

class RentalUnitDialog extends StatefulWidget {
  const RentalUnitDialog({
    super.key,
    required this.shops,
    required this.variants,
    this.initialShopId,
  });
  final List<Map<String, dynamic>> shops, variants;
  final int? initialShopId;
  @override
  State<RentalUnitDialog> createState() => _RentalUnitDialogState();
}

class _RentalUnitDialogState extends State<RentalUnitDialog> {
  final _form = GlobalKey<FormState>();
  final _code = TextEditingController();
  int? _variantId, _shopId;
  @override
  void initState() {
    super.initState();
    _shopId = widget.initialShopId;
  }

  @override
  void dispose() {
    _code.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => AlertDialog(
    title: const Text('Novi komad opreme'),
    content: SizedBox(
      width: 520,
      child: Form(
        key: _form,
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            DropdownButtonFormField<int>(
              initialValue: _shopId,
              decoration: const InputDecoration(labelText: 'Poslovnica'),
              items: widget.shops
                  .map(
                    (x) => DropdownMenuItem(
                      value: x['id'] as int,
                      child: Text('${x['resort']} · ${x['name']}'),
                    ),
                  )
                  .toList(),
              onChanged: (v) => _shopId = v,
              validator: (v) => v == null ? 'Odaberite poslovnicu.' : null,
            ),
            const SizedBox(height: 12),
            DropdownButtonFormField<int>(
              initialValue: _variantId,
              decoration: const InputDecoration(
                labelText: 'Varijanta proizvoda',
              ),
              items: widget.variants
                  .map(
                    (x) => DropdownMenuItem(
                      value: x['id'] as int,
                      child: Text(
                        '${x['product']} · ${x['size']} · ${x['dailyRate']} EUR/dan',
                      ),
                    ),
                  )
                  .toList(),
              onChanged: (v) => _variantId = v,
              validator: (v) => v == null ? 'Odaberite opremu.' : null,
            ),
            const SizedBox(height: 12),
            TextFormField(
              controller: _code,
              maxLength: 80,
              decoration: const InputDecoration(labelText: 'Inventarski kod'),
              validator: (v) => v == null || v.trim().isEmpty
                  ? 'Unesite inventarski kod.'
                  : null,
            ),
          ],
        ),
      ),
    ),
    actions: [
      TextButton(
        onPressed: () => Navigator.pop(context),
        child: const Text('Odustani'),
      ),
      FilledButton(
        onPressed: () {
          if (_form.currentState!.validate())
            Navigator.pop(context, [
              '$_variantId',
              '$_shopId',
              _code.text.trim(),
            ]);
        },
        child: const Text('Dodaj'),
      ),
    ],
  );
}

class RentalReservationDialog extends StatefulWidget {
  const RentalReservationDialog({
    super.key,
    required this.shops,
    required this.variants,
  });
  final List<Map<String, dynamic>> shops;
  final List<Map<String, dynamic>> variants;

  @override
  State<RentalReservationDialog> createState() =>
      _RentalReservationDialogState();
}

class _RentalReservationDialogState extends State<RentalReservationDialog> {
  final _form = GlobalKey<FormState>();
  final _email = TextEditingController();
  final _quantity = TextEditingController(text: '1');
  late int? _shopId;
  late int? _variantId;
  late DateTime _startDate;
  late DateTime _endDate;

  @override
  void initState() {
    super.initState();
    _shopId = widget.shops.first['id'] as int?;
    _variantId = widget.variants.first['id'] as int?;
    _startDate = DateUtils.dateOnly(DateTime.now());
    _endDate = _startDate;
  }

  @override
  void dispose() {
    _email.dispose();
    _quantity.dispose();
    super.dispose();
  }

  String _date(DateTime value) => value.toIso8601String().substring(0, 10);

  Future<void> _chooseDate({required bool start}) async {
    final today = DateUtils.dateOnly(DateTime.now());
    final selected = await showDatePicker(
      context: context,
      initialDate: start ? _startDate : _endDate,
      firstDate: start ? today : _startDate,
      lastDate: start
          ? today.add(const Duration(days: 365))
          : _startDate.add(const Duration(days: 30)),
    );
    if (selected == null || !mounted) return;
    setState(() {
      if (start) {
        _startDate = selected;
        if (_endDate.isBefore(_startDate)) _endDate = _startDate;
      } else {
        _endDate = selected;
      }
    });
  }

  void _save() {
    if (!_form.currentState!.validate()) return;
    Navigator.pop(context, {
      'customerEmail': _email.text.trim(),
      'variantId': _variantId,
      'shopId': _shopId,
      'startDate': _date(_startDate),
      'endDate': _date(_endDate),
      'quantity': int.parse(_quantity.text.trim()),
    });
  }

  @override
  Widget build(BuildContext context) => AlertDialog(
    title: const Text('Nova rezervacija najma'),
    content: SizedBox(
      width: 560,
      child: SingleChildScrollView(
        child: Form(
          key: _form,
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              TextFormField(
                controller: _email,
                decoration: const InputDecoration(
                  labelText: 'Email kupca',
                  helperText: 'Kupac mora imati aktivan SkiHub racun.',
                ),
                keyboardType: TextInputType.emailAddress,
                validator: (value) {
                  final email = value?.trim() ?? '';
                  return RegExp(r'^[^\s@]+@[^\s@]+\.[^\s@]+$').hasMatch(email)
                      ? null
                      : 'Unesite ispravnu email adresu kupca.';
                },
              ),
              const SizedBox(height: 12),
              DropdownButtonFormField<int>(
                initialValue: _shopId,
                decoration: const InputDecoration(labelText: 'Poslovnica'),
                items: widget.shops
                    .map(
                      (shop) => DropdownMenuItem<int>(
                        value: shop['id'] as int,
                        child: Text('${shop['resort']} | ${shop['name']}'),
                      ),
                    )
                    .toList(),
                onChanged: (value) => setState(() => _shopId = value),
                validator: (value) =>
                    value == null ? 'Odaberite poslovnicu.' : null,
              ),
              const SizedBox(height: 12),
              DropdownButtonFormField<int>(
                initialValue: _variantId,
                decoration: const InputDecoration(
                  labelText: 'Oprema i varijanta',
                ),
                items: widget.variants
                    .map(
                      (variant) => DropdownMenuItem<int>(
                        value: variant['id'] as int,
                        child: Text(
                          '${variant['product']} | ${variant['size']} | ${variant['sku']} | ${variant['dailyRate']} EUR/dan',
                        ),
                      ),
                    )
                    .toList(),
                onChanged: (value) => setState(() => _variantId = value),
                validator: (value) =>
                    value == null ? 'Odaberite opremu.' : null,
              ),
              const SizedBox(height: 16),
              Row(
                children: [
                  Expanded(
                    child: OutlinedButton.icon(
                      onPressed: () => _chooseDate(start: true),
                      icon: const Icon(Icons.calendar_today),
                      label: Text('Od: ${_date(_startDate)}'),
                    ),
                  ),
                  const SizedBox(width: 12),
                  Expanded(
                    child: OutlinedButton.icon(
                      onPressed: () => _chooseDate(start: false),
                      icon: const Icon(Icons.event),
                      label: Text('Do: ${_date(_endDate)}'),
                    ),
                  ),
                ],
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _quantity,
                decoration: const InputDecoration(labelText: 'Kolicina'),
                keyboardType: TextInputType.number,
                validator: (value) {
                  final quantity = int.tryParse(value?.trim() ?? '');
                  return quantity == null || quantity < 1 || quantity > 10
                      ? 'Kolicina mora biti izmedu 1 i 10.'
                      : null;
                },
              ),
              const SizedBox(height: 8),
              const Align(
                alignment: Alignment.centerLeft,
                child: Text(
                  'Raspolozivost ce se ponovo provjeriti pri potvrdi rezervacije.',
                ),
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
      FilledButton(onPressed: _save, child: const Text('Rezervisi')),
    ],
  );
}

class RentalReturnDialog extends StatefulWidget {
  const RentalReturnDialog({super.key, required this.reservation});
  final Map<String, dynamic> reservation;
  @override
  State<RentalReturnDialog> createState() => _RentalReturnDialogState();
}

class _RentalReturnDialogState extends State<RentalReturnDialog> {
  final _form = GlobalKey<FormState>();
  final _notes = TextEditingController();
  final _lateFee = TextEditingController(text: '0');
  int _condition = 1;
  @override
  void dispose() {
    _notes.dispose();
    _lateFee.dispose();
    super.dispose();
  }

  void _save() {
    if (!_form.currentState!.validate()) return;
    Navigator.pop(context, {
      'condition': _condition,
      'notes': _notes.text.trim(),
      'lateFee': double.parse(_lateFee.text.trim().replaceAll(',', '.')),
    });
  }

  @override
  Widget build(BuildContext context) {
    final codes = (widget.reservation['inventoryCodes'] as List? ?? [])
        .cast<String>();
    return AlertDialog(
      title: const Text('Evidencija povrata'),
      content: SizedBox(
        width: 460,
        child: Form(
          key: _form,
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              Align(
                alignment: Alignment.centerLeft,
                child: Text(
                  'Kupac: ${widget.reservation['customer']} | ${widget.reservation['product']} | ${widget.reservation['quantity']} kom.',
                ),
              ),
              const SizedBox(height: 8),
              Align(
                alignment: Alignment.centerLeft,
                child: Text(
                  codes.isEmpty
                      ? 'Nema povezanih inventarskih kodova za pregled.'
                      : 'Inventarski kodovi: ${codes.join(', ')}',
                ),
              ),
              const SizedBox(height: 12),
              DropdownButtonFormField<int>(
                initialValue: _condition,
                decoration: const InputDecoration(
                  labelText: 'Stanje vracene opreme',
                ),
                items: const [
                  DropdownMenuItem(value: 1, child: Text('Ispravno')),
                  DropdownMenuItem(
                    value: 2,
                    child: Text('Potrebno servisiranje'),
                  ),
                  DropdownMenuItem(value: 3, child: Text('Osteceno')),
                ],
                onChanged: (value) => setState(() => _condition = value ?? 1),
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _notes,
                maxLength: 500,
                decoration: const InputDecoration(
                  labelText: 'Napomena o povratu',
                ),
              ),
              TextFormField(
                controller: _lateFee,
                decoration: const InputDecoration(
                  labelText: 'Naknada za kasnjenje (EUR)',
                ),
                keyboardType: const TextInputType.numberWithOptions(
                  decimal: true,
                ),
                validator: (value) =>
                    value == null ||
                        !RegExp(r'^\d{1,16}([.,]\d{1,2})?$')
                            .hasMatch(value.trim())
                    ? 'Unesite iznos sa najvise dvije decimale.'
                    : null,
              ),
            ],
          ),
        ),
      ),
      actions: [
        TextButton(
          onPressed: () => Navigator.pop(context),
          child: const Text('Odustani'),
        ),
        FilledButton(onPressed: _save, child: const Text('Evidentiraj povrat')),
      ],
    );
  }
}

class EquipmentStatusDialog extends StatefulWidget {
  const EquipmentStatusDialog({
    super.key,
    required this.status,
    required this.requiresNote,
  });
  final int status;
  final bool requiresNote;
  @override
  State<EquipmentStatusDialog> createState() => _EquipmentStatusDialogState();
}

class _EquipmentStatusDialogState extends State<EquipmentStatusDialog> {
  final _form = GlobalKey<FormState>();
  final _note = TextEditingController();
  @override
  void dispose() {
    _note.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final requiresNote = widget.requiresNote;
    return AlertDialog(
      title: Text(
        widget.status == 1
            ? 'Vrati opremu u dostupno stanje'
            : widget.status == 2
            ? 'Blokiraj opremu za servis'
            : 'Oznaci opremu kao ostecenu',
      ),
      content: SizedBox(
        width: 400,
        child: Form(
          key: _form,
          child: TextFormField(
            controller: _note,
            maxLength: 500,
            autofocus: requiresNote,
            decoration: const InputDecoration(labelText: 'Razlog ili napomena'),
            validator: (value) =>
                requiresNote && (value == null || value.trim().isEmpty)
                ? 'Unesite razlog blokade.'
                : null,
          ),
        ),
      ),
      actions: [
        TextButton(
          onPressed: () => Navigator.pop(context),
          child: const Text('Odustani'),
        ),
        FilledButton(
          onPressed: () {
            if (_form.currentState!.validate())
              Navigator.pop(context, _note.text.trim());
          },
          child: const Text('Sacuvaj'),
        ),
      ],
    );
  }
}
